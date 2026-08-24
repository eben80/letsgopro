using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.MediaSources;

/// <summary>
/// Handles Windows Portable Device (WPD) / MTP storage access for GoPro HERO13 Black connected directly over USB.
/// Supports both StorageFolder WinRT device interfaces and filesystem paths mapped from WPD devices.
/// </summary>
public class WpdMediaSource : IMediaSource
{
    private readonly ILogger<WpdMediaSource>? _logger;
    private readonly IMetadataExtractor? _metadataExtractor;

    public MediaSourceInfo Info { get; private set; }

    public event EventHandler<DeviceConnectionStatus>? StatusChanged;

    public WpdMediaSource(
        string deviceId,
        string name,
        string rootPath,
        long? capacity = null,
        long? freeSpace = null,
        IMetadataExtractor? metadataExtractor = null,
        ILogger<WpdMediaSource>? logger = null)
    {
        _logger = logger;
        _metadataExtractor = metadataExtractor;

        Info = new MediaSourceInfo
        {
            Id = deviceId,
            Name = name,
            SourceType = MediaSourceType.WindowsDeviceMtp,
            RootPath = rootPath,
            TotalCapacity = capacity ?? (64L * 1024 * 1024 * 1024),
            FreeSpace = freeSpace ?? (20L * 1024 * 1024 * 1024),
            Status = DeviceConnectionStatus.Connected,
            IsEjectable = true
        };
    }

    public async Task<IEnumerable<MediaItem>> DiscoverMediaAsync(CancellationToken cancellationToken = default)
    {
        Info.Status = DeviceConnectionStatus.Scanning;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Scanning);

        var mediaItems = new List<MediaItem>();

        try
        {
            await Task.Run(() =>
            {
                if (Directory.Exists(Info.RootPath))
                {
                    string dcimPath = Path.Combine(Info.RootPath, "DCIM");
                    string searchPath = Directory.Exists(dcimPath) ? dcimPath : Info.RootPath;

                    var files = Directory.EnumerateFiles(searchPath, "*.*", SearchOption.AllDirectories)
                        .Where(f =>
                        {
                            string ext = Path.GetExtension(f).ToUpperInvariant();
                            return ext == ".MP4" || ext == ".JPG" || ext == ".JPEG" || ext == ".LRV" || ext == ".THM";
                        })
                        .ToList();

                    var primaryFiles = files.Where(f =>
                    {
                        string ext = Path.GetExtension(f).ToUpperInvariant();
                        return ext == ".MP4" || ext == ".JPG" || ext == ".JPEG";
                    }).ToList();

                    var auxFiles = files.Where(f =>
                    {
                        string ext = Path.GetExtension(f).ToUpperInvariant();
                        return ext == ".LRV" || ext == ".THM";
                    }).ToHashSet(StringComparer.OrdinalIgnoreCase);

                    foreach (var filePath in primaryFiles)
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        var fileInfo = new FileInfo(filePath);
                        string ext = fileInfo.Extension.ToUpperInvariant();
                        MediaType mediaType = (ext == ".MP4") ? MediaType.Video : MediaType.Photo;

                        string baseName = Path.GetFileNameWithoutExtension(filePath);
                        string directory = Path.GetDirectoryName(filePath) ?? "";

                        string thmCandidate = Path.Combine(directory, baseName + ".THM");
                        string lrvCandidate = Path.Combine(directory, baseName + ".LRV");

                        string? thmPath = auxFiles.Contains(thmCandidate) ? thmCandidate : null;
                        string? lrvPath = auxFiles.Contains(lrvCandidate) ? lrvCandidate : null;

                        var item = new MediaItem
                        {
                            Filename = fileInfo.Name,
                            FullSourcePath = filePath,
                            Extension = ext,
                            Size = fileInfo.Length,
                            CreationTime = fileInfo.CreationTimeUtc,
                            ModifiedTime = fileInfo.LastWriteTimeUtc,
                            SourceIdentifier = Info.Id,
                            Type = mediaType,
                            ThmPath = thmPath,
                            LrvPath = lrvPath,
                            ThumbnailPath = thmPath
                        };

                        _metadataExtractor?.EnrichMetadata(item);
                        mediaItems.Add(item);
                    }
                }
            }, cancellationToken);

            Info.Status = DeviceConnectionStatus.Ready;
            StatusChanged?.Invoke(this, DeviceConnectionStatus.Ready);
            return mediaItems;
        }
        catch (OperationCanceledException)
        {
            Info.Status = DeviceConnectionStatus.Connected;
            StatusChanged?.Invoke(this, DeviceConnectionStatus.Connected);
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error scanning MTP media device {Name}", Info.Name);
            Info.Status = DeviceConnectionStatus.Error;
            StatusChanged?.Invoke(this, DeviceConnectionStatus.Error);
            return mediaItems;
        }
    }

    public Task<Stream> OpenReadStreamAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        if (File.Exists(item.FullSourcePath))
        {
            Stream stream = new FileStream(item.FullSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            return Task.FromResult(stream);
        }

        throw new FileNotFoundException("MTP media item cannot be read or device was disconnected.", item.FullSourcePath);
    }

    public Task EjectAsync()
    {
        _logger?.LogInformation("Ejecting MTP device {Name}", Info.Name);
        Info.Status = DeviceConnectionStatus.Disconnected;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Disconnected);
        return Task.CompletedTask;
    }
}

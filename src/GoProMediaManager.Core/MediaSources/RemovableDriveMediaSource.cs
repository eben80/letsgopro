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

public class RemovableDriveMediaSource : IMediaSource
{
    private readonly ILogger<RemovableDriveMediaSource>? _logger;
    private readonly IMetadataExtractor? _metadataExtractor;

    public MediaSourceInfo Info { get; private set; }

    public event EventHandler<DeviceConnectionStatus>? StatusChanged;

    public RemovableDriveMediaSource(DriveInfo driveInfo, IMetadataExtractor? metadataExtractor = null, ILogger<RemovableDriveMediaSource>? logger = null)
    {
        _logger = logger;
        _metadataExtractor = metadataExtractor;

        long totalCapacity = 0;
        long freeSpace = 0;

        try
        {
            if (driveInfo.IsReady)
            {
                totalCapacity = driveInfo.TotalSize;
                freeSpace = driveInfo.AvailableFreeSpace;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to read drive size for {DriveName}", driveInfo.Name);
        }

        string volumeLabel = string.IsNullOrWhiteSpace(driveInfo.VolumeLabel) ? "Removable Drive" : driveInfo.VolumeLabel;
        string displayName = $"{volumeLabel} ({driveInfo.Name.TrimEnd('\\')})";

        Info = new MediaSourceInfo
        {
            Id = $"DRIVE_{driveInfo.Name.Replace(":", "").Replace("\\", "")}",
            Name = displayName,
            SourceType = MediaSourceType.RemovableDrive,
            RootPath = driveInfo.Name,
            TotalCapacity = totalCapacity,
            FreeSpace = freeSpace,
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
                string root = Info.RootPath;
                string dcimPath = Path.Combine(root, "DCIM");

                string searchPath = Directory.Exists(dcimPath) ? dcimPath : root;
                if (!Directory.Exists(searchPath))
                {
                    _logger?.LogWarning("Path does not exist: {Path}", searchPath);
                    return;
                }

                // Recursively find files
                var files = Directory.EnumerateFiles(searchPath, "*.*", SearchOption.AllDirectories)
                    .Where(f =>
                    {
                        string ext = Path.GetExtension(f).ToUpperInvariant();
                        return ext == ".MP4" || ext == ".JPG" || ext == ".JPEG" || ext == ".LRV" || ext == ".THM";
                    })
                    .ToList();

                // Group files by base name / DCIM folder to pair THM / LRV with primary MP4/JPG
                var primaryFiles = files.Where(f =>
                {
                    string ext = Path.GetExtension(f).ToUpperInvariant();
                    return ext == ".MP4" || ext == ".JPG" || ext == ".JPEG";
                }).ToList();

                var auxiliaryFiles = files.Where(f =>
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

                    // Find corresponding .THM and .LRV files if available
                    string thmCandidate = Path.Combine(directory, baseName + ".THM");
                    string lrvCandidate = Path.Combine(directory, baseName + ".LRV");

                    string? thmPath = auxiliaryFiles.Contains(thmCandidate) ? thmCandidate : null;
                    string? lrvPath = auxiliaryFiles.Contains(lrvCandidate) ? lrvCandidate : null;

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
                        ThumbnailPath = thmPath // Fast THM thumbnail fallback if present!
                    };

                    // Extract metadata if available
                    if (_metadataExtractor != null)
                    {
                        _metadataExtractor.EnrichMetadata(item);
                    }

                    mediaItems.Add(item);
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
            _logger?.LogError(ex, "Error scanning media on removable drive {RootPath}", Info.RootPath);
            Info.Status = DeviceConnectionStatus.Error;
            StatusChanged?.Invoke(this, DeviceConnectionStatus.Error);
            return mediaItems;
        }
    }

    public Task<Stream> OpenReadStreamAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(item.FullSourcePath))
        {
            throw new FileNotFoundException("Source media file was not found. Drive may have been disconnected.", item.FullSourcePath);
        }

        Stream stream = new FileStream(item.FullSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task EjectAsync()
    {
        _logger?.LogInformation("Eject requested for drive {RootPath}", Info.RootPath);
        Info.Status = DeviceConnectionStatus.Disconnected;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Disconnected);
        return Task.CompletedTask;
    }
}

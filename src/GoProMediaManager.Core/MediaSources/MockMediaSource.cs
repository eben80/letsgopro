using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.MediaSources;

public class MockMediaSource : IMediaSource
{
    private readonly string _tempDirectory;
    private readonly bool _simulateDisconnect;
    private bool _isDisconnected = false;

    public MediaSourceInfo Info { get; private set; }

    public event EventHandler<DeviceConnectionStatus>? StatusChanged;

    public MockMediaSource(string? tempDir = null, bool simulateDisconnect = false)
    {
        _simulateDisconnect = simulateDisconnect;
        _tempDirectory = tempDir ?? Path.Combine(Path.GetTempPath(), "GoProMockDevice_" + Guid.NewGuid().ToString("N"));

        Info = new MediaSourceInfo
        {
            Id = "MOCK_HERO13_BLACK",
            Name = "GoPro HERO13 Black (USB Mock)",
            SourceType = MediaSourceType.Mock,
            RootPath = _tempDirectory,
            TotalCapacity = 128L * 1024 * 1024 * 1024, // 128 GB
            FreeSpace = 45L * 1024 * 1024 * 1024,      // 45 GB
            Status = DeviceConnectionStatus.Connected,
            IsEjectable = true
        };

        InitializeMockFilesystem();
    }

    private void InitializeMockFilesystem()
    {
        string dcimPath = Path.Combine(_tempDirectory, "DCIM", "100GOPRO");
        Directory.CreateDirectory(dcimPath);

        // Generate synthetic Hero13 media files
        CreateSyntheticFile(Path.Combine(dcimPath, "GX010001.MP4"), 15 * 1024 * 1024); // 15MB MP4
        CreateSyntheticFile(Path.Combine(dcimPath, "GX010001.THM"), 128 * 1024);       // 128KB THM
        CreateSyntheticFile(Path.Combine(dcimPath, "GX010001.LRV"), 1 * 1024 * 1024);  // 1MB LRV

        CreateSyntheticFile(Path.Combine(dcimPath, "GX010002.MP4"), 25 * 1024 * 1024); // 25MB MP4
        CreateSyntheticFile(Path.Combine(dcimPath, "GX010002.THM"), 128 * 1024);

        CreateSyntheticFile(Path.Combine(dcimPath, "GH010003.MP4"), 50 * 1024 * 1024); // 50MB MP4

        CreateSyntheticFile(Path.Combine(dcimPath, "GOPR0004.JPG"), 4 * 1024 * 1024);  // 4MB Photo
        CreateSyntheticFile(Path.Combine(dcimPath, "GOPR0005.JPG"), 5 * 1024 * 1024);  // 5MB Photo

        // Secret or non-user LRV alone to ensure filtering works correctly
        CreateSyntheticFile(Path.Combine(dcimPath, "ORPHAN.LRV"), 512 * 1024);
        CreateSyntheticFile(Path.Combine(dcimPath, "ORPHAN.THM"), 64 * 1024);
    }

    private static void CreateSyntheticFile(string path, long sizeInBytes)
    {
        if (File.Exists(path)) return;

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        // Write header
        byte[] header = Encoding.UTF8.GetBytes("GoPro HERO13 Mock Media File Header\n");
        fs.Write(header, 0, header.Length);

        if (sizeInBytes > header.Length)
        {
            fs.SetLength(sizeInBytes);
        }
    }

    public Task<IEnumerable<MediaItem>> DiscoverMediaAsync(CancellationToken cancellationToken = default)
    {
        if (_isDisconnected)
        {
            throw new InvalidOperationException("Device is disconnected.");
        }

        Info.Status = DeviceConnectionStatus.Scanning;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Scanning);

        var dcimPath = Path.Combine(_tempDirectory, "DCIM");
        var mediaItems = new List<MediaItem>();

        if (Directory.Exists(dcimPath))
        {
            var files = Directory.EnumerateFiles(dcimPath, "*.*", SearchOption.AllDirectories)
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

                bool isVideo = mediaType == MediaType.Video;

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
                    Duration = isVideo ? TimeSpan.FromSeconds(30 + mediaItems.Count * 15) : null,
                    Width = isVideo ? 3840 : 5568,
                    Height = isVideo ? 2160 : 4872,
                    FrameRate = isVideo ? 59.94 : null,
                    Codec = isVideo ? "HEVC / H.265" : "JPEG",
                    IsHdr = isVideo && (mediaItems.Count % 2 == 0),
                    Is10Bit = isVideo,
                    ColorProfile = "GP-Log",
                    CameraModel = "GoPro HERO13 Black",
                    Lens = "Wide",
                    ThmPath = thmPath,
                    LrvPath = lrvPath,
                    ThumbnailPath = thmPath
                };

                mediaItems.Add(item);
            }
        }

        Info.Status = DeviceConnectionStatus.Ready;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Ready);

        return Task.FromResult<IEnumerable<MediaItem>>(mediaItems);
    }

    public Task<Stream> OpenReadStreamAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        if (_isDisconnected)
        {
            throw new InvalidOperationException("Device was disconnected.");
        }

        if (!File.Exists(item.FullSourcePath))
        {
            throw new FileNotFoundException("Mock file not found", item.FullSourcePath);
        }

        Stream stream = new FileStream(item.FullSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public void SimulateDisconnect()
    {
        _isDisconnected = true;
        Info.Status = DeviceConnectionStatus.Disconnected;
        StatusChanged?.Invoke(this, DeviceConnectionStatus.Disconnected);
    }

    public Task EjectAsync()
    {
        SimulateDisconnect();
        return Task.CompletedTask;
    }

    public void Cleanup()
    {
        try
        {
            if (Directory.Exists(_tempDirectory))
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup exceptions
        }
    }
}

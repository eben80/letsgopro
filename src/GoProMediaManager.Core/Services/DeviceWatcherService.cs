using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.Services;

public class DeviceWatcherService : IDisposable
{
    private readonly ILogger<DeviceWatcherService>? _logger;
    private readonly IMetadataExtractor? _metadataExtractor;
    private readonly Timer _pollingTimer;
    private readonly List<IMediaSource> _activeSources = new();
    private readonly object _lock = new();

    public event EventHandler<IMediaSource>? SourceAdded;
    public event EventHandler<IMediaSource>? SourceRemoved;
    public event EventHandler<IReadOnlyList<IMediaSource>>? SourcesChanged;

    public IReadOnlyList<IMediaSource> ActiveSources
    {
        get
        {
            lock (_lock)
            {
                return _activeSources.ToList().AsReadOnly();
            }
        }
    }

    public DeviceWatcherService(IMetadataExtractor? metadataExtractor = null, ILogger<DeviceWatcherService>? logger = null)
    {
        _metadataExtractor = metadataExtractor;
        _logger = logger;

        // Poll for drive changes every 3 seconds
        _pollingTimer = new Timer(OnPollTimerTick, null, 0, 3000);
    }

    public void AddSource(IMediaSource source)
    {
        lock (_lock)
        {
            if (!_activeSources.Any(s => s.Info.Id == source.Info.Id))
            {
                _activeSources.Add(source);
                _logger?.LogInformation("Device source added: {Name} ({Id})", source.Info.Name, source.Info.Id);
                SourceAdded?.Invoke(this, source);
                SourcesChanged?.Invoke(this, ActiveSources);
            }
        }
    }

    public void RemoveSource(string sourceId)
    {
        IMediaSource? sourceToRemove = null;
        lock (_lock)
        {
            sourceToRemove = _activeSources.FirstOrDefault(s => s.Info.Id == sourceId);
            if (sourceToRemove != null)
            {
                _activeSources.Remove(sourceToRemove);
                _logger?.LogInformation("Device source removed: {Name} ({Id})", sourceToRemove.Info.Name, sourceToRemove.Info.Id);
            }
        }

        if (sourceToRemove != null)
        {
            SourceRemoved?.Invoke(this, sourceToRemove);
            SourcesChanged?.Invoke(this, ActiveSources);
        }
    }

    public void ScanDevices()
    {
        try
        {
            // 1. Enumerate standard Removable drives
            var removableDrives = DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.Removable || d.DriveType == DriveType.Fixed)
                .Where(IsGoProCompatibleDrive)
                .ToList();

            var currentDriveIds = new HashSet<string>();

            foreach (var drive in removableDrives)
            {
                string id = $"DRIVE_{drive.Name.Replace(":", "").Replace("\\", "")}";
                currentDriveIds.Add(id);

                lock (_lock)
                {
                    if (!_activeSources.Any(s => s.Info.Id == id))
                    {
                        var source = new RemovableDriveMediaSource(drive, _metadataExtractor);
                        _activeSources.Add(source);
                        _logger?.LogInformation("Detected GoPro drive: {Name}", source.Info.Name);
                        SourceAdded?.Invoke(this, source);
                    }
                }
            }

            // Clean up removed removable drives (keep Mock and WPD sources if manually added)
            List<IMediaSource> removed = new();
            lock (_lock)
            {
                foreach (var active in _activeSources.ToList())
                {
                    if (active.Info.SourceType == MediaSourceType.RemovableDrive && !currentDriveIds.Contains(active.Info.Id))
                    {
                        removed.Add(active);
                        _activeSources.Remove(active);
                    }
                }
            }

            foreach (var rem in removed)
            {
                _logger?.LogInformation("Removed disconnected drive: {Name}", rem.Info.Name);
                SourceRemoved?.Invoke(this, rem);
            }

            if (removed.Count > 0)
            {
                SourcesChanged?.Invoke(this, ActiveSources);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error scanning devices");
        }
    }

    private static bool IsGoProCompatibleDrive(DriveInfo drive)
    {
        try
        {
            if (!drive.IsReady) return false;

            string dcimPath = Path.Combine(drive.Name, "DCIM");
            if (!Directory.Exists(dcimPath)) return false;

            // Check if DCIM contains GoPro media or subfolders like 100GOPRO
            var subDirs = Directory.GetDirectories(dcimPath);
            if (subDirs.Any(d => Path.GetFileName(d).ToUpper().Contains("GOPRO") || Path.GetFileName(d).ToUpper().StartsWith("100")))
            {
                return true;
            }

            // Or check for MP4/JPG directly inside DCIM
            var files = Directory.GetFiles(dcimPath, "*.*", SearchOption.AllDirectories);
            return files.Any(f =>
            {
                string ext = Path.GetExtension(f).ToUpperInvariant();
                return ext == ".MP4" || ext == ".JPG" || ext == ".JPEG";
            });
        }
        catch
        {
            return false;
        }
    }

    private void OnPollTimerTick(object? state)
    {
        ScanDevices();
    }

    public void Dispose()
    {
        _pollingTimer?.Dispose();
    }
}

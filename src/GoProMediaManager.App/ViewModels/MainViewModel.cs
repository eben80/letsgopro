using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Logging;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DeviceWatcherService _deviceWatcher;
    private readonly MediaDiscoveryService _discoveryService;
    private readonly TransferEngine _transferEngine;
    private readonly SettingsService _settingsService;
    private readonly ILogger<MainViewModel>? _logger;

    public MediaBrowserViewModel MediaBrowser { get; }
    public PreviewViewModel Preview { get; }
    public TransferViewModel Transfer { get; }
    public SettingsViewModel Settings { get; }

    public ObservableCollection<IMediaSource> AvailableSources { get; } = new();

    [ObservableProperty]
    private IMediaSource? _selectedSource;

    [ObservableProperty]
    private DeviceConnectionStatus _status = DeviceConnectionStatus.Disconnected;

    [ObservableProperty]
    private string _statusText = "Disconnected";

    [ObservableProperty]
    private string _deviceName = "No GoPro Connected";

    [ObservableProperty]
    private string _storageCapacityText = "No storage found";

    [ObservableProperty]
    private double _storageFreePercentage;

    public MainViewModel(
        DeviceWatcherService deviceWatcher,
        MediaDiscoveryService discoveryService,
        ThumbnailService thumbnailService,
        TransferEngine transferEngine,
        SettingsService settingsService,
        StructuredFileLoggerProvider loggerProvider,
        ILogger<MainViewModel>? logger = null)
    {
        _deviceWatcher = deviceWatcher;
        _discoveryService = discoveryService;
        _transferEngine = transferEngine;
        _settingsService = settingsService;
        _logger = logger;

        MediaBrowser = new MediaBrowserViewModel(discoveryService, thumbnailService);
        Preview = new PreviewViewModel();
        Transfer = new TransferViewModel();
        Settings = new SettingsViewModel(settingsService, thumbnailService, loggerProvider);

        MediaBrowser.ItemDoubleClicked += (s, item) => Preview.OpenPreview(item);

        _deviceWatcher.SourcesChanged += OnSourcesChanged;

        _deviceWatcher.ScanDevices();
        if (_deviceWatcher.ActiveSources.Count == 0)
        {
            var mockSource = new MockMediaSource();
            _deviceWatcher.AddSource(mockSource);
        }
    }

    private void OnSourcesChanged(object? sender, IReadOnlyList<IMediaSource> sources)
    {
        AvailableSources.Clear();
        foreach (var source in sources)
        {
            AvailableSources.Add(source);
        }

        if (SelectedSource == null || !sources.Contains(SelectedSource))
        {
            SelectedSource = sources.FirstOrDefault();
        }
    }

    partial void OnSelectedSourceChanged(IMediaSource? value)
    {
        if (value != null)
        {
            DeviceName = value.Info.Name;
            StorageCapacityText = value.Info.FreeSpaceString;
            StorageFreePercentage = value.Info.FreeSpacePercentage;
            Status = value.Info.Status;
            StatusText = value.Info.Status.ToString();

            _ = RefreshMediaAsync();
        }
        else
        {
            DeviceName = "No GoPro Connected";
            StorageCapacityText = "No storage found";
            StorageFreePercentage = 0;
            Status = DeviceConnectionStatus.Disconnected;
            StatusText = "Disconnected";
            _ = MediaBrowser.SetMediaItemsAsync(Enumerable.Empty<MediaItem>());
        }
    }

    [RelayCommand]
    public async Task RefreshMediaAsync()
    {
        if (SelectedSource == null) return;

        try
        {
            Status = DeviceConnectionStatus.Scanning;
            StatusText = "Scanning DCIM...";

            var items = await _discoveryService.ScanSourceAsync(SelectedSource);
            await MediaBrowser.SetMediaItemsAsync(items);

            Status = DeviceConnectionStatus.Ready;
            StatusText = "Ready";
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to scan media");
            Status = DeviceConnectionStatus.Error;
            StatusText = "Scan Error";
        }
    }

    [RelayCommand]
    public async Task EjectDeviceAsync()
    {
        if (SelectedSource != null)
        {
            await SelectedSource.EjectAsync();
            _deviceWatcher.RemoveSource(SelectedSource.Info.Id);
        }
    }

    [RelayCommand]
    public async Task StartImportSelectedAsync()
    {
        if (SelectedSource == null) return;

        var selectedItems = MediaBrowser.DisplayItems
            .Where(vm => vm.IsSelected)
            .Select(vm => vm.Item)
            .ToList();

        if (selectedItems.Count == 0) return;

        Status = DeviceConnectionStatus.Importing;
        StatusText = "Importing...";
        Transfer.StartTransfer();

        var progress = new Progress<TransferProgress>(Transfer.UpdateProgress);

        try
        {
            await _transferEngine.ExecuteTransferAsync(
                SelectedSource,
                selectedItems,
                _settingsService.CurrentSettings,
                progress,
                Transfer.CancellationToken);

            Status = DeviceConnectionStatus.Ready;
            StatusText = "Import Complete";
        }
        catch (OperationCanceledException)
        {
            Status = DeviceConnectionStatus.Ready;
            StatusText = "Import Cancelled";
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during import");
            Status = DeviceConnectionStatus.Error;
            StatusText = "Import Failed";
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        Settings.OpenSettings();
    }
}

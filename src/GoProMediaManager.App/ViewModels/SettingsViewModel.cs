using System;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using GoProMediaManager.Core.Logging;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;

namespace GoProMediaManager.App.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly ThumbnailService _thumbnailService;
    private readonly StructuredFileLoggerProvider _loggerProvider;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private string _importDestination = string.Empty;

    [ObservableProperty]
    private FolderOrganizationMode _folderOrganization;

    [ObservableProperty]
    private DuplicateHandlingMode _duplicateHandling;

    [ObservableProperty]
    private bool _verifyAfterCopy;

    [ObservableProperty]
    private string _customTripName = "GoPro Media";

    [ObservableProperty]
    private string _cachePath = string.Empty;

    public Visibility IsOpenVisibility => IsOpen ? Visibility.Visible : Visibility.Collapsed;

    public SettingsViewModel(SettingsService settingsService, ThumbnailService thumbnailService, StructuredFileLoggerProvider loggerProvider)
    {
        _settingsService = settingsService;
        _thumbnailService = thumbnailService;
        _loggerProvider = loggerProvider;

        LoadFromSettings();
    }

    public void LoadFromSettings()
    {
        var settings = _settingsService.CurrentSettings;
        ImportDestination = settings.DefaultImportDestination;
        FolderOrganization = settings.FolderOrganization;
        DuplicateHandling = settings.DuplicateHandling;
        VerifyAfterCopy = settings.VerifyAfterCopy;
        CustomTripName = settings.CustomTripName;
        CachePath = settings.ThumbnailCachePath;
    }

    public void OpenSettings()
    {
        LoadFromSettings();
        IsOpen = true;
        OnPropertyChanged(nameof(IsOpenVisibility));
    }

    [RelayCommand]
    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            DefaultImportDestination = ImportDestination,
            FolderOrganization = FolderOrganization,
            DuplicateHandling = DuplicateHandling,
            VerifyAfterCopy = VerifyAfterCopy,
            CustomTripName = CustomTripName,
            ThumbnailCachePath = CachePath
        };

        _settingsService.SaveSettings(settings);
        IsOpen = false;
        OnPropertyChanged(nameof(IsOpenVisibility));
    }

    [RelayCommand]
    private void CloseSettings()
    {
        LoadFromSettings();
        IsOpen = false;
        OnPropertyChanged(nameof(IsOpenVisibility));
    }

    [RelayCommand]
    private void ClearThumbnailCache()
    {
        _thumbnailService.ClearCache();
    }

    [RelayCommand]
    private void ViewLogs()
    {
        try
        {
            string logPath = _loggerProvider.LogFilePath;
            if (File.Exists(logPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = logPath,
                    UseShellExecute = true
                });
            }
        }
        catch { }
    }
}

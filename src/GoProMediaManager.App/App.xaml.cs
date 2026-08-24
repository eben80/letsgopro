using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using GoProMediaManager.App.ViewModels;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Logging;
using GoProMediaManager.Core.Services;

namespace GoProMediaManager.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    private Window? _mainWindow;

    public App()
    {
        InitializeComponent();

        var services = new ServiceCollection();

        // Register core services
        services.AddSingleton<StructuredFileLoggerProvider>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<ThumbnailService>();
        services.AddSingleton<IMetadataExtractor, Mp4MetadataExtractor>();
        services.AddSingleton<MediaDiscoveryService>();
        services.AddSingleton<FolderPathGenerator>();
        services.AddSingleton<DuplicateDetector>();
        services.AddSingleton<TransferEngine>();
        services.AddSingleton<DeviceWatcherService>();

        // Register ViewModels
        services.AddSingleton<MainViewModel>();

        Services = services.BuildServiceProvider();
    }

    private void InitializeComponent()
    {
        // Handled by WinUI XAML compiler code generator when built on Windows.
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _mainWindow = new MainWindow();
        _mainWindow.Activate();
    }
}

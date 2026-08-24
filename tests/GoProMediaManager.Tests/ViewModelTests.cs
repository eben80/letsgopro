using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GoProMediaManager.App.ViewModels;
using GoProMediaManager.Core.Logging;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;
using Xunit;

namespace GoProMediaManager.Tests;

public class ViewModelTests
{
    [Fact]
    public async Task MainViewModel_InitializesWithMockSourceAndDiscoversMedia()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "VMTest_" + Guid.NewGuid().ToString("N"));
        try
        {
            var loggerProvider = new StructuredFileLoggerProvider();
            var settingsService = new SettingsService(Path.Combine(tempDir, "settings.json"));
            var thumbnailService = new ThumbnailService(Path.Combine(tempDir, "thumbs"));
            var metadataExtractor = new Mp4MetadataExtractor();
            var discoveryService = new MediaDiscoveryService();
            var transferEngine = new TransferEngine();
            var deviceWatcher = new DeviceWatcherService(metadataExtractor);

            var mainVm = new MainViewModel(
                deviceWatcher,
                discoveryService,
                thumbnailService,
                transferEngine,
                settingsService,
                loggerProvider);

            Assert.NotNull(mainVm.SelectedSource);
            Assert.NotEmpty(mainVm.AvailableSources);

            await mainVm.RefreshMediaAsync();

            Assert.Equal(5, mainVm.MediaBrowser.DisplayItems.Count);
            Assert.Equal(DeviceConnectionStatus.Ready, mainVm.Status);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task MediaBrowserViewModel_SelectAndDeselectAll_UpdatesCount()
    {
        var mockSource = new MockMediaSource();
        var discoveryService = new MediaDiscoveryService();
        var thumbnailService = new ThumbnailService();
        var browserVm = new MediaBrowserViewModel(discoveryService, thumbnailService);

        try
        {
            var items = await mockSource.DiscoverMediaAsync();
            await browserVm.SetMediaItemsAsync(items);

            Assert.Equal(5, browserVm.TotalSelectedCount);

            browserVm.DeselectAllCommand.Execute(null);
            Assert.Equal(0, browserVm.TotalSelectedCount);

            browserVm.SelectAllCommand.Execute(null);
            Assert.Equal(5, browserVm.TotalSelectedCount);
        }
        finally
        {
            mockSource.Cleanup();
        }
    }
}

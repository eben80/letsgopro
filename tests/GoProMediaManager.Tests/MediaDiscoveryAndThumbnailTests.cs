using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Services;
using Xunit;

namespace GoProMediaManager.Tests;

public class MediaDiscoveryAndThumbnailTests
{
    [Fact]
    public async Task ThumbnailService_UsesThmFileWhenAvailable()
    {
        string tempCache = Path.Combine(Path.GetTempPath(), "ThumbCache_" + Guid.NewGuid().ToString("N"));
        var thumbnailService = new ThumbnailService(tempCache);
        var mockSource = new MockMediaSource();

        try
        {
            var media = (await mockSource.DiscoverMediaAsync()).ToList();
            var itemWithThm = media.First(m => !string.IsNullOrEmpty(m.ThmPath));

            string? thumbPath = await thumbnailService.GetOrGenerateThumbnailAsync(itemWithThm);

            Assert.NotNull(thumbPath);
            Assert.Equal(itemWithThm.ThmPath, thumbPath);
        }
        finally
        {
            mockSource.Cleanup();
            if (Directory.Exists(tempCache)) Directory.Delete(tempCache, true);
        }
    }

    [Fact]
    public async Task MediaDiscoveryService_FiltersAndSortsCorrectly()
    {
        var mockSource = new MockMediaSource();
        var discoveryService = new MediaDiscoveryService();

        try
        {
            var media = await discoveryService.ScanSourceAsync(mockSource);

            // Filter for Video only
            var videoOnly = discoveryService.FilterAndSort(media, new MediaFilterOptions
            {
                TypeFilter = MediaType.Video
            });

            Assert.All(videoOnly, item => Assert.Equal(MediaType.Video, item.Type));

            // Sort by Filename Ascending
            var sortedByName = discoveryService.FilterAndSort(media, new MediaFilterOptions
            {
                SortBy = SortField.Filename,
                SortDescending = false
            });

            Assert.True(string.Compare(sortedByName.First().Filename, sortedByName.Last().Filename, StringComparison.Ordinal) < 0);
        }
        finally
        {
            mockSource.Cleanup();
        }
    }
}

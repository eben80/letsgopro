using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.MediaSources;
using Xunit;

namespace GoProMediaManager.Tests;

public class MockMediaSourceTests
{
    [Fact]
    public async Task MockMediaSource_DiscoversHero13Media_ExcludesStandaloneLrvAndThm()
    {
        var mockSource = new MockMediaSource();
        try
        {
            var media = (await mockSource.DiscoverMediaAsync()).ToList();

            // Check primary media count (3 videos: GX010001, GX010002, GH010003, and 2 photos: GOPR0004, GOPR0005)
            Assert.Equal(5, media.Count);

            // Verify ORPHAN.LRV and ORPHAN.THM were filtered out from primary items
            Assert.DoesNotContain(media, item => item.Filename.Contains("ORPHAN"));

            // Verify GX010001 has paired THM and LRV paths set
            var gx1 = media.First(m => m.Filename == "GX010001.MP4");
            Assert.NotNull(gx1.ThmPath);
            Assert.NotNull(gx1.LrvPath);
            Assert.EndsWith("GX010001.THM", gx1.ThmPath);
            Assert.EndsWith("GX010001.LRV", gx1.LrvPath);

            // Verify metadata
            Assert.Equal("GoPro HERO13 Black", gx1.CameraModel);
            Assert.Equal(3840, gx1.Width);
            Assert.Equal(2160, gx1.Height);
            Assert.Equal(MediaType.Video, gx1.Type);
        }
        finally
        {
            mockSource.Cleanup();
        }
    }

    [Fact]
    public async Task MockMediaSource_SimulateDisconnect_ThrowsAndChangesStatus()
    {
        var mockSource = new MockMediaSource();
        try
        {
            DeviceConnectionStatus? lastStatus = null;
            mockSource.StatusChanged += (sender, status) => lastStatus = status;

            mockSource.SimulateDisconnect();

            Assert.Equal(DeviceConnectionStatus.Disconnected, mockSource.Info.Status);
            Assert.Equal(DeviceConnectionStatus.Disconnected, lastStatus);

            var items = (await new MockMediaSource().DiscoverMediaAsync()).ToList();
            await Assert.ThrowsAsync<InvalidOperationException>(() => mockSource.OpenReadStreamAsync(items[0]));
        }
        finally
        {
            mockSource.Cleanup();
        }
    }
}

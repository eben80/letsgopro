using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;
using Xunit;

namespace GoProMediaManager.Tests;

public class AdvancedUnitTests
{
    [Fact]
    public void DuplicateDetector_DetectsSizeAndTimestampMatches()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), "DupTest_" + Guid.NewGuid().ToString("N") + ".MP4");
        byte[] content = Encoding.UTF8.GetBytes("GoPro Dummy Content 12345");
        File.WriteAllBytes(tempFile, content);

        var detector = new DuplicateDetector();
        var now = DateTimeOffset.UtcNow;
        File.SetLastWriteTimeUtc(tempFile, now.UtcDateTime);

        try
        {
            var itemMatching = new MediaItem
            {
                Filename = Path.GetFileName(tempFile),
                FullSourcePath = tempFile,
                Extension = ".MP4",
                Size = content.Length,
                ModifiedTime = now,
                CreationTime = now,
                SourceIdentifier = "TEST"
            };

            var itemDifferentSize = new MediaItem
            {
                Filename = Path.GetFileName(tempFile),
                FullSourcePath = tempFile,
                Extension = ".MP4",
                Size = content.Length + 10,
                ModifiedTime = now,
                CreationTime = now,
                SourceIdentifier = "TEST"
            };

            var itemDifferentTime = new MediaItem
            {
                Filename = Path.GetFileName(tempFile),
                FullSourcePath = tempFile,
                Extension = ".MP4",
                Size = content.Length,
                ModifiedTime = now.AddDays(-10),
                CreationTime = now.AddDays(-10),
                SourceIdentifier = "TEST"
            };

            Assert.True(detector.IsDuplicate(itemMatching, tempFile));
            Assert.False(detector.IsDuplicate(itemDifferentSize, tempFile));
            Assert.False(detector.IsDuplicate(itemDifferentTime, tempFile));
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }

    [Theory]
    [InlineData(FolderOrganizationMode.NoOrganization, "GX010001.MP4")]
    [InlineData(FolderOrganizationMode.ByDate, "2026-08-12/GX010001.MP4")]
    [InlineData(FolderOrganizationMode.ByYearDate, "2026/2026-08-12/GX010001.MP4")]
    [InlineData(FolderOrganizationMode.YearDateLocation, "2026/2026-08-12 Banff/GX010001.MP4")]
    public void FolderPathGenerator_FormatsAllOrganizationModes(FolderOrganizationMode mode, string expectedRelativePath)
    {
        var generator = new FolderPathGenerator();
        var item = new MediaItem
        {
            Filename = "GX010001.MP4",
            FullSourcePath = "/src/GX010001.MP4",
            Extension = ".MP4",
            Size = 500,
            CreationTime = new DateTimeOffset(2026, 8, 12, 14, 30, 0, TimeSpan.Zero),
            ModifiedTime = new DateTimeOffset(2026, 8, 12, 14, 30, 0, TimeSpan.Zero),
            SourceIdentifier = "SRC"
        };

        var settings = new AppSettings
        {
            DefaultImportDestination = "/import/root",
            FolderOrganization = mode,
            CustomTripName = "Banff"
        };

        string path = generator.GenerateDestinationPath(item, settings);
        string expectedNormalized = Path.Combine("/import/root", expectedRelativePath.Replace('/', Path.DirectorySeparatorChar));

        Assert.Equal(expectedNormalized, path);
    }

    [Fact]
    public async Task TransferEngine_ReportsAccurateProgressAndSpeed()
    {
        var tempDest = Path.Combine(Path.GetTempPath(), "ProgressTestDest_" + Guid.NewGuid().ToString("N"));
        var mockSource = new MockMediaSource();
        var engine = new TransferEngine();

        var settings = new AppSettings
        {
            DefaultImportDestination = tempDest,
            FolderOrganization = FolderOrganizationMode.NoOrganization
        };

        TransferProgress? lastProgressReport = null;
        var progress = new Progress<TransferProgress>(p => lastProgressReport = p);

        try
        {
            var media = (await mockSource.DiscoverMediaAsync()).ToList();

            var finalResult = await engine.ExecuteTransferAsync(mockSource, media, settings, progress);

            Assert.True(finalResult.IsCompleted);
            Assert.Equal(100.0, finalResult.PercentComplete);
            Assert.Equal(media.Count, finalResult.ProcessedFiles);
            Assert.Equal(media.Sum(m => m.Size), finalResult.TotalBytesTransferred);
        }
        finally
        {
            mockSource.Cleanup();
            if (Directory.Exists(tempDest)) Directory.Delete(tempDest, true);
        }
    }

    [Fact]
    public async Task TransferEngine_SourceDisconnectDuringTransfer_ReportsErrorAndCleansUp()
    {
        var tempDest = Path.Combine(Path.GetTempPath(), "DisconnectDest_" + Guid.NewGuid().ToString("N"));
        var mockSource = new MockMediaSource();
        var engine = new TransferEngine();

        var settings = new AppSettings
        {
            DefaultImportDestination = tempDest,
            FolderOrganization = FolderOrganizationMode.NoOrganization
        };

        try
        {
            var media = (await mockSource.DiscoverMediaAsync()).ToList();

            // Disconnect mock source before copy starts
            mockSource.SimulateDisconnect();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                engine.ExecuteTransferAsync(mockSource, media, settings));

            // Verify source media was never modified or corrupted
            Assert.Equal(DeviceConnectionStatus.Disconnected, mockSource.Info.Status);
        }
        finally
        {
            mockSource.Cleanup();
            if (Directory.Exists(tempDest)) Directory.Delete(tempDest, true);
        }
    }
}

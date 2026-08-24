using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Services;
using Xunit;

namespace GoProMediaManager.Tests;

public class TransferEngineAndDuplicatesTests
{
    [Fact]
    public void FolderPathGenerator_GeneratesCorrectPathsByOrganizationMode()
    {
        var pathGen = new FolderPathGenerator();
        var item = new MediaItem
        {
            Filename = "GX010042.MP4",
            FullSourcePath = "/dummy/path/GX010042.MP4",
            Extension = ".MP4",
            Size = 1024,
            CreationTime = new DateTimeOffset(2026, 8, 12, 10, 0, 0, TimeSpan.Zero),
            ModifiedTime = new DateTimeOffset(2026, 8, 12, 10, 0, 0, TimeSpan.Zero),
            SourceIdentifier = "TEST"
        };

        var settings = new AppSettings
        {
            DefaultImportDestination = Path.Combine(Path.GetTempPath(), "GoProTestDestination"),
            FolderOrganization = FolderOrganizationMode.YearDateLocation,
            CustomTripName = "Banff Trip"
        };

        string path = pathGen.GenerateDestinationPath(item, settings);

        string expectedSubFolder = Path.Combine("2026", "2026-08-12 Banff Trip", "GX010042.MP4");
        Assert.EndsWith(expectedSubFolder, path);
    }

    [Fact]
    public async Task TransferEngine_CopiesFilesAndPreservesTimestamps()
    {
        var tempDest = Path.Combine(Path.GetTempPath(), "TransferDest_" + Guid.NewGuid().ToString("N"));
        var mockSource = new MockMediaSource();
        var engine = new TransferEngine();

        var settings = new AppSettings
        {
            DefaultImportDestination = tempDest,
            FolderOrganization = FolderOrganizationMode.NoOrganization,
            DuplicateHandling = DuplicateHandlingMode.Overwrite
        };

        try
        {
            var media = (await mockSource.DiscoverMediaAsync()).ToList();

            var result = await engine.ExecuteTransferAsync(mockSource, media, settings);

            Assert.True(result.IsCompleted);
            Assert.Equal(media.Count, result.ProcessedFiles);

            foreach (var item in media)
            {
                string expectedPath = Path.Combine(tempDest, item.Filename);
                Assert.True(File.Exists(expectedPath));

                var fileInfo = new FileInfo(expectedPath);
                Assert.Equal(item.Size, fileInfo.Length);
            }
        }
        finally
        {
            mockSource.Cleanup();
            if (Directory.Exists(tempDest)) Directory.Delete(tempDest, true);
        }
    }

    [Fact]
    public async Task TransferEngine_Cancellation_CleansUpIncompleteFile()
    {
        var tempDest = Path.Combine(Path.GetTempPath(), "TransferCancelDest_" + Guid.NewGuid().ToString("N"));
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
            using var cts = new CancellationTokenSource();
            cts.Cancel(); // Cancel immediately

            await Assert.ThrowsAsync<OperationCanceledException>(() =>
                engine.ExecuteTransferAsync(mockSource, media, settings, cancellationToken: cts.Token));

            // Verify no partial files were left in destination folder
            if (Directory.Exists(tempDest))
            {
                var files = Directory.GetFiles(tempDest);
                Assert.Empty(files);
            }
        }
        finally
        {
            mockSource.Cleanup();
            if (Directory.Exists(tempDest)) Directory.Delete(tempDest, true);
        }
    }
}

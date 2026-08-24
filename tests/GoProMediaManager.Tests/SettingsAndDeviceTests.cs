using System;
using System.IO;
using System.Linq;
using GoProMediaManager.Core.Logging;
using GoProMediaManager.Core.MediaSources;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;
using Microsoft.Extensions.Logging;
using Xunit;

namespace GoProMediaManager.Tests;

public class SettingsAndDeviceTests
{
    [Fact]
    public void SettingsService_SavesAndLoadsSettings()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), "SettingsTest_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var service = new SettingsService(tempPath);
            var settings = service.CurrentSettings;

            settings.CustomTripName = "Rocky Mountains";
            settings.FolderOrganization = FolderOrganizationMode.ByYearDate;
            settings.VerifyAfterCopy = true;

            service.SaveSettings(settings);

            // Re-load from disk
            var service2 = new SettingsService(tempPath);
            Assert.Equal("Rocky Mountains", service2.CurrentSettings.CustomTripName);
            Assert.Equal(FolderOrganizationMode.ByYearDate, service2.CurrentSettings.FolderOrganization);
            Assert.True(service2.CurrentSettings.VerifyAfterCopy);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    [Fact]
    public void StructuredFileLogger_WritesLogEntriesToFile()
    {
        string tempLog = Path.Combine(Path.GetTempPath(), "LogTest_" + Guid.NewGuid().ToString("N") + ".log");
        try
        {
            var provider = new StructuredFileLoggerProvider(tempLog);
            var logger = provider.CreateLogger("TestCategory");

            logger.LogInformation("Device detection started for {DeviceName}", "HERO13 Black");
            logger.LogError(new InvalidOperationException("Simulated exception"), "Failed to scan card");

            Assert.True(File.Exists(tempLog));
            string content = File.ReadAllText(tempLog);

            Assert.Contains("HERO13 Black", content);
            Assert.Contains("Simulated exception", content);
            Assert.Contains("[Information]", content);
            Assert.Contains("[Error]", content);
        }
        finally
        {
            if (File.Exists(tempLog)) File.Delete(tempLog);
        }
    }

    [Fact]
    public void DeviceWatcherService_AddsAndRemovesMockSources()
    {
        using var watcher = new DeviceWatcherService();
        var mockSource = new MockMediaSource();

        try
        {
            bool addedFired = false;
            bool removedFired = false;

            watcher.SourceAdded += (s, src) => addedFired = true;
            watcher.SourceRemoved += (s, src) => removedFired = true;

            watcher.AddSource(mockSource);

            Assert.True(addedFired);
            Assert.Single(watcher.ActiveSources);
            Assert.Equal(mockSource.Info.Id, watcher.ActiveSources[0].Info.Id);

            watcher.RemoveSource(mockSource.Info.Id);

            Assert.True(removedFired);
            Assert.Empty(watcher.ActiveSources);
        }
        finally
        {
            mockSource.Cleanup();
        }
    }
}

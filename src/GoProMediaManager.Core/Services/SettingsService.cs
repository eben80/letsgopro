using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using GoProMediaManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.Services;

public class SettingsService
{
    private readonly string _settingsFilePath;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly ILogger<SettingsService>? _logger;

    public AppSettings CurrentSettings { get; private set; }

    public SettingsService(string? customPath = null, ILogger<SettingsService>? logger = null)
    {
        _logger = logger;
        _settingsFilePath = customPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoProMediaManager",
            "settings.json");

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        CurrentSettings = LoadSettings();
    }

    public AppSettings LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                string json = File.ReadAllText(_settingsFilePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                if (settings != null)
                {
                    CurrentSettings = settings;
                    return settings;
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to load settings from {Path}. Using defaults.", _settingsFilePath);
        }

        CurrentSettings = new AppSettings();
        SaveSettings(CurrentSettings);
        return CurrentSettings;
    }

    public void SaveSettings(AppSettings settings)
    {
        try
        {
            string? directory = Path.GetDirectoryName(_settingsFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(settings, _jsonOptions);
            File.WriteAllText(_settingsFilePath, json);
            CurrentSettings = settings;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to save settings to {Path}", _settingsFilePath);
        }
    }
}

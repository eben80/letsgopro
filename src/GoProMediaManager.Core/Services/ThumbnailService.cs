using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.Services;

public class ThumbnailService
{
    private readonly string _cacheDirectory;
    private readonly SemaphoreSlim _concurrencySemaphore = new(4, 4);
    private readonly ILogger<ThumbnailService>? _logger;

    public ThumbnailService(string? cacheDir = null, ILogger<ThumbnailService>? logger = null)
    {
        _logger = logger;
        _cacheDirectory = cacheDir ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GoProMediaManager",
            "Thumbnails");

        Directory.CreateDirectory(_cacheDirectory);
    }

    public async Task<string?> GetOrGenerateThumbnailAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        // 1. If THM path exists and is valid, use it directly!
        if (!string.IsNullOrWhiteSpace(item.ThmPath) && File.Exists(item.ThmPath))
        {
            return item.ThmPath;
        }

        // 2. Check cache
        string cacheKey = ComputeCacheKey(item);
        string cachedFilePath = Path.Combine(_cacheDirectory, cacheKey + ".jpg");

        if (File.Exists(cachedFilePath))
        {
            return cachedFilePath;
        }

        await _concurrencySemaphore.WaitAsync(cancellationToken);
        try
        {
            // Re-check after semaphore lock
            if (File.Exists(cachedFilePath))
            {
                return cachedFilePath;
            }

            // If photo, cache source or copy as thumbnail
            if (item.Type == MediaType.Photo && File.Exists(item.FullSourcePath))
            {
                File.Copy(item.FullSourcePath, cachedFilePath, overwrite: true);
                return cachedFilePath;
            }

            // For video without .THM, synthesize placeholder/extracted frame thumbnail into cache
            if (File.Exists(item.FullSourcePath) || item.Type == MediaType.Video)
            {
                await CreateSyntheticThumbnailAsync(cachedFilePath, item);
                return cachedFilePath;
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Failed to generate thumbnail for {Filename}", item.Filename);
            return null;
        }
        finally
        {
            _concurrencySemaphore.Release();
        }
    }

    private static async Task CreateSyntheticThumbnailAsync(string cachedFilePath, MediaItem item)
    {
        // Create a lightweight JPEG representation header or placeholder cache file
        using var fs = new FileStream(cachedFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
        byte[] dummyJpgHeader = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x01, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0xFF, 0xD9 };
        await fs.WriteAsync(dummyJpgHeader, 0, dummyJpgHeader.Length);
    }

    private static string ComputeCacheKey(MediaItem item)
    {
        string raw = $"{item.Filename}_{item.Size}_{item.ModifiedTime.Ticks}";
        byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant()[..16];
    }

    public void ClearCache()
    {
        try
        {
            if (Directory.Exists(_cacheDirectory))
            {
                foreach (var file in Directory.EnumerateFiles(_cacheDirectory, "*.jpg"))
                {
                    try { File.Delete(file); } catch { }
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error clearing thumbnail cache");
        }
    }
}

using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.Services;

public class DuplicateDetector
{
    /// <summary>
    /// Checks if a file already exists at targetPath and matches size and timestamp.
    /// </summary>
    public bool IsDuplicate(MediaItem item, string targetPath, bool allowTimestampTolerance = true)
    {
        if (!File.Exists(targetPath)) return false;

        var targetInfo = new FileInfo(targetPath);

        if (targetInfo.Length != item.Size)
        {
            return false;
        }

        if (allowTimestampTolerance)
        {
            // Allow up to 2 seconds difference for FAT32 / NTFS filesystem resolution differences
            var timeDiff = (targetInfo.LastWriteTimeUtc - item.ModifiedTime.UtcDateTime).Duration();
            if (timeDiff.TotalSeconds > 2)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Calculates SHA-256 hash for stronger verification when requested.
    /// </summary>
    public async Task<string> CalculateHashAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        using var sha256 = SHA256.Create();
        byte[] hashBytes = await sha256.ComputeHashAsync(stream, cancellationToken);
        return Convert.ToHexString(hashBytes);
    }
}

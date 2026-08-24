using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GoProMediaManager.Core.Abstractions;
using GoProMediaManager.Core.Models;
using Microsoft.Extensions.Logging;

namespace GoProMediaManager.Core.Services;

public class TransferEngine
{
    private readonly FolderPathGenerator _pathGenerator;
    private readonly DuplicateDetector _duplicateDetector;
    private readonly ILogger<TransferEngine>? _logger;

    public TransferEngine(FolderPathGenerator? pathGenerator = null, DuplicateDetector? duplicateDetector = null, ILogger<TransferEngine>? logger = null)
    {
        _pathGenerator = pathGenerator ?? new FolderPathGenerator();
        _duplicateDetector = duplicateDetector ?? new DuplicateDetector();
        _logger = logger;
    }

    public async Task<TransferProgress> ExecuteTransferAsync(
        IMediaSource source,
        IEnumerable<MediaItem> itemsToTransfer,
        AppSettings settings,
        IProgress<TransferProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var itemList = itemsToTransfer.ToList();
        long totalBytesToTransfer = itemList.Sum(i => i.Size);

        var transferProgress = new TransferProgress
        {
            TotalFiles = itemList.Count,
            ProcessedFiles = 0,
            TotalBytesToTransfer = totalBytesToTransfer,
            TotalBytesTransferred = 0,
            StatusMessage = "Starting import..."
        };

        progress?.Report(transferProgress);

        var stopwatch = Stopwatch.StartNew();
        long lastBytesTransferred = 0;
        long lastTicks = stopwatch.ElapsedTicks;

        for (int i = 0; i < itemList.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var item = itemList[i];
            transferProgress.CurrentFileName = item.Filename;
            transferProgress.CurrentFileBytes = 0;
            transferProgress.CurrentFileTotalBytes = item.Size;
            transferProgress.StatusMessage = $"Transferring {item.Filename} ({i + 1}/{itemList.Count})";
            progress?.Report(transferProgress);

            string destinationPath = _pathGenerator.GenerateDestinationPath(item, settings);
            string? destinationDir = Path.GetDirectoryName(destinationPath);

            if (!string.IsNullOrEmpty(destinationDir) && !Directory.Exists(destinationDir))
            {
                Directory.CreateDirectory(destinationDir);
            }

            // Duplicate handling check
            if (_duplicateDetector.IsDuplicate(item, destinationPath))
            {
                if (settings.DuplicateHandling == DuplicateHandlingMode.Skip)
                {
                    _logger?.LogInformation("Skipping duplicate file: {Filename}", item.Filename);
                    transferProgress.ProcessedFiles++;
                    transferProgress.TotalBytesTransferred += item.Size;
                    transferProgress.PercentComplete = (double)transferProgress.TotalBytesTransferred / Math.Max(1, totalBytesToTransfer) * 100.0;
                    progress?.Report(transferProgress);
                    continue;
                }
            }

            // Perform File Copy
            bool copySuccess = false;
            try
            {
                using var sourceStream = await source.OpenReadStreamAsync(item, cancellationToken);
                using var destStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None, 1048576, useAsync: true);

                byte[] buffer = new byte[1048576]; // 1MB buffer
                int bytesRead;

                while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken)) > 0)
                {
                    await destStream.WriteAsync(buffer, 0, bytesRead, cancellationToken);

                    transferProgress.CurrentFileBytes += bytesRead;
                    transferProgress.TotalBytesTransferred += bytesRead;

                    long currentTicks = stopwatch.ElapsedTicks;
                    double elapsedSeconds = (double)(currentTicks - lastTicks) / Stopwatch.Frequency;

                    if (elapsedSeconds >= 0.5) // Update speed every half second
                    {
                        double bytesDelta = transferProgress.TotalBytesTransferred - lastBytesTransferred;
                        double currentSpeed = bytesDelta / elapsedSeconds;

                        transferProgress.SpeedBytesPerSecond = currentSpeed;

                        if (currentSpeed > 0)
                        {
                            long remainingBytes = Math.Max(0, totalBytesToTransfer - transferProgress.TotalBytesTransferred);
                            transferProgress.EstimatedRemaining = TimeSpan.FromSeconds(remainingBytes / currentSpeed);
                        }

                        lastBytesTransferred = transferProgress.TotalBytesTransferred;
                        lastTicks = currentTicks;
                    }

                    transferProgress.PercentComplete = (double)transferProgress.TotalBytesTransferred / Math.Max(1, totalBytesToTransfer) * 100.0;
                    progress?.Report(transferProgress);
                }

                copySuccess = true;
            }
            catch (OperationCanceledException)
            {
                // Clean up incomplete destination file on cancel
                _logger?.LogWarning("Transfer cancelled by user. Cleaning up incomplete file: {Path}", destinationPath);
                try { if (File.Exists(destinationPath)) File.Delete(destinationPath); } catch { }

                transferProgress.IsCancelled = true;
                transferProgress.StatusMessage = "Transfer cancelled.";
                progress?.Report(transferProgress);
                throw;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to copy file {Filename} to {Destination}", item.Filename, destinationPath);
                // Clean up corrupt/partial destination file on error
                try { if (File.Exists(destinationPath)) File.Delete(destinationPath); } catch { }

                transferProgress.HasErrors = true;
                transferProgress.ErrorDetails = $"Failed to copy {item.Filename}: {ex.Message}";
                transferProgress.StatusMessage = $"Error copying {item.Filename}";
                progress?.Report(transferProgress);
                throw;
            }

            if (copySuccess)
            {
                // Preserve original source timestamps on destination file
                try
                {
                    File.SetLastWriteTimeUtc(destinationPath, item.ModifiedTime.UtcDateTime);
                    File.SetCreationTimeUtc(destinationPath, item.CreationTime.UtcDateTime);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Could not set timestamps on {Path}", destinationPath);
                }

                // Optional post-copy verification
                if (settings.VerifyAfterCopy)
                {
                    transferProgress.StatusMessage = $"Verifying {item.Filename}...";
                    progress?.Report(transferProgress);

                    using var sourceStreamVer = await source.OpenReadStreamAsync(item, cancellationToken);
                    using var destStreamVer = new FileStream(destinationPath, FileMode.Open, FileAccess.Read, FileShare.Read);

                    string sourceHash = await _duplicateDetector.CalculateHashAsync(sourceStreamVer, cancellationToken);
                    string destHash = await _duplicateDetector.CalculateHashAsync(destStreamVer, cancellationToken);

                    if (sourceHash != destHash)
                    {
                        try { File.Delete(destinationPath); } catch { }
                        throw new IOException($"Post-transfer SHA-256 verification failed for {item.Filename}. Target file deleted.");
                    }
                }

                transferProgress.ProcessedFiles++;
                progress?.Report(transferProgress);
            }
        }

        stopwatch.Stop();
        transferProgress.IsCompleted = true;
        transferProgress.StatusMessage = $"Import complete! {transferProgress.ProcessedFiles} of {transferProgress.TotalFiles} files copied.";
        progress?.Report(transferProgress);

        return transferProgress;
    }
}

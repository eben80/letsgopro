using System;

namespace GoProMediaManager.Core.Models;

public class TransferProgress
{
    public int TotalFiles { get; set; }
    public int ProcessedFiles { get; set; }
    public string CurrentFileName { get; set; } = string.Empty;
    public long CurrentFileBytes { get; set; }
    public long CurrentFileTotalBytes { get; set; }
    public long TotalBytesTransferred { get; set; }
    public long TotalBytesToTransfer { get; set; }
    public double SpeedBytesPerSecond { get; set; }
    public TimeSpan EstimatedRemaining { get; set; }
    public double PercentComplete { get; set; }
    public string StatusMessage { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool IsCancelled { get; set; }
    public bool HasErrors { get; set; }
    public string? ErrorDetails { get; set; }

    public string SpeedFormatted => $"{SpeedBytesPerSecond / (1024.0 * 1024.0):0.0} MB/s";
    public string EtaFormatted => EstimatedRemaining.Hours > 0
        ? EstimatedRemaining.ToString(@"hh\:mm\:ss")
        : EstimatedRemaining.ToString(@"mm\:ss");

    public string TransferredSizeFormatted => $"{TotalBytesTransferred / (1024.0 * 1024.0 * 1024.0):0.00} GB / {TotalBytesToTransfer / (1024.0 * 1024.0 * 1024.0):0.00} GB";
}

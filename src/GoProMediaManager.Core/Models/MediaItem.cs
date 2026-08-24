using System;

namespace GoProMediaManager.Core.Models;

public class MediaItem
{
    public required string Filename { get; set; }
    public required string FullSourcePath { get; set; }
    public required string Extension { get; set; }
    public long Size { get; set; }
    public DateTimeOffset CreationTime { get; set; }
    public DateTimeOffset ModifiedTime { get; set; }
    public TimeSpan? Duration { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public double? FrameRate { get; set; }
    public string? Codec { get; set; }
    public bool IsHdr { get; set; }
    public bool Is10Bit { get; set; }
    public string? ColorProfile { get; set; }
    public string? CameraModel { get; set; } = "GoPro HERO13 Black";
    public string? Lens { get; set; }
    public string? GpsInfo { get; set; }
    public string? ThumbnailPath { get; set; }
    public required string SourceIdentifier { get; set; }
    public MediaType Type { get; set; }
    public bool IsSelected { get; set; } = true;

    // Associated GoPro THM file path if exists
    public string? ThmPath { get; set; }

    // Associated GoPro LRV file path if exists
    public string? LrvPath { get; set; }

    public string ResolutionString => (Width.HasValue && Height.HasValue) ? $"{Width}x{Height}" : "Unknown";
    public string DurationString => Duration.HasValue ? Duration.Value.ToString(@"hh\:mm\:ss") : "N/A";
    public string FormattedSize => FormatSize(Size);

    private static string FormatSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB", "TB" };
        int counter = 0;
        decimal number = bytes;
        while (Math.Round(number / 1024) >= 1)
        {
            number /= 1024;
            counter++;
            if (counter >= suffixes.Length - 1) break;
        }
        return $"{number:n2} {suffixes[counter]}";
    }
}

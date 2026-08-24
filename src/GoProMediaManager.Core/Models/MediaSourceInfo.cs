using System;

namespace GoProMediaManager.Core.Models;

public class MediaSourceInfo
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public MediaSourceType SourceType { get; set; }
    public required string RootPath { get; set; }
    public long? TotalCapacity { get; set; }
    public long? FreeSpace { get; set; }
    public DeviceConnectionStatus Status { get; set; } = DeviceConnectionStatus.Connected;
    public bool IsEjectable { get; set; } = true;

    public string FreeSpaceString
    {
        get
        {
            if (!FreeSpace.HasValue || !TotalCapacity.HasValue) return "Unknown";
            double freeGb = FreeSpace.Value / (1024.0 * 1024.0 * 1024.0);
            double totalGb = TotalCapacity.Value / (1024.0 * 1024.0 * 1024.0);
            return $"{freeGb:0.0} GB free of {totalGb:0.0} GB";
        }
    }

    public double FreeSpacePercentage
    {
        get
        {
            if (!FreeSpace.HasValue || !TotalCapacity.HasValue || TotalCapacity.Value == 0) return 0;
            return ((double)FreeSpace.Value / TotalCapacity.Value) * 100.0;
        }
    }
}

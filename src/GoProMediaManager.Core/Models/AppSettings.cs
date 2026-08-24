using System;
using System.IO;

namespace GoProMediaManager.Core.Models;

public class AppSettings
{
    public string DefaultImportDestination { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
        "GoProImports");

    public FolderOrganizationMode FolderOrganization { get; set; } = FolderOrganizationMode.YearDateLocation;

    public DuplicateHandlingMode DuplicateHandling { get; set; } = DuplicateHandlingMode.Skip;

    public bool VerifyAfterCopy { get; set; } = false;

    public string CustomTripName { get; set; } = "GoPro Media";

    public string ThumbnailCachePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GoProMediaManager",
        "Thumbnails");

    public bool AutoScanOnConnect { get; set; } = true;
}

using System;
using System.IO;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.Core.Services;

public class FolderPathGenerator
{
    public string GenerateDestinationPath(MediaItem item, AppSettings settings)
    {
        string baseDir = settings.DefaultImportDestination;
        var date = item.CreationTime != default ? item.CreationTime : item.ModifiedTime;

        string year = date.ToString("yyyy");
        string month = date.ToString("MM");
        string day = date.ToString("dd");
        string dateFormatted = date.ToString("yyyy-MM-dd");

        string tripName = string.IsNullOrWhiteSpace(settings.CustomTripName) ? "GoPro" : settings.CustomTripName.Trim();

        string folderSubPath = settings.FolderOrganization switch
        {
            FolderOrganizationMode.NoOrganization => "",
            FolderOrganizationMode.ByDate => dateFormatted,
            FolderOrganizationMode.ByYearDate => Path.Combine(year, dateFormatted),
            FolderOrganizationMode.YearDateLocation => Path.Combine(year, $"{dateFormatted} {tripName}"),
            _ => Path.Combine(year, dateFormatted)
        };

        string targetDirectory = string.IsNullOrEmpty(folderSubPath)
            ? baseDir
            : Path.Combine(baseDir, folderSubPath);

        return Path.Combine(targetDirectory, item.Filename);
    }
}

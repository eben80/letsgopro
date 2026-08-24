namespace GoProMediaManager.Core.Models;

public enum MediaType
{
    Unknown,
    Video,
    Photo
}

public enum DeviceConnectionStatus
{
    Disconnected,
    Connected,
    Scanning,
    Ready,
    Importing,
    Error
}

public enum MediaSourceType
{
    RemovableDrive,
    WindowsDeviceMtp,
    Mock
}

public enum FolderOrganizationMode
{
    NoOrganization,
    ByDate,
    ByYearDate,
    YearDateLocation
}

public enum DuplicateHandlingMode
{
    Ask,
    Skip,
    Overwrite
}

using CommunityToolkit.Mvvm.ComponentModel;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.App.ViewModels;

public partial class MediaItemViewModel : ObservableObject
{
    public MediaItem Item { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string? _cachedThumbnailPath;

    public string Filename => Item.Filename;
    public string FormattedSize => Item.FormattedSize;
    public string ResolutionString => Item.ResolutionString;
    public string DurationString => Item.DurationString;
    public string FormattedFps => Item.FrameRate.HasValue ? $"{Item.FrameRate.Value:0} FPS" : "";
    public string FormattedDate => Item.CreationTime.ToString("yyyy-MM-dd HH:mm");
    public MediaType Type => Item.Type;
    public string Codec => Item.Codec ?? "N/A";
    public bool IsVideo => Item.Type == MediaType.Video;
    public bool IsPhoto => Item.Type == MediaType.Photo;
    public bool IsHdr => Item.IsHdr;
    public bool Is10Bit => Item.Is10Bit;

    public MediaItemViewModel(MediaItem item)
    {
        Item = item;
        _isSelected = item.IsSelected;
        _cachedThumbnailPath = item.ThumbnailPath;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        Item.IsSelected = value;
    }
}

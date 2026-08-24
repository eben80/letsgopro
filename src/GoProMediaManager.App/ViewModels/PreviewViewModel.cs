using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.App.ViewModels;

public partial class PreviewViewModel : ObservableObject
{
    [ObservableProperty]
    private MediaItemViewModel? _previewItem;

    [ObservableProperty]
    private bool _isOpen;

    public void OpenPreview(MediaItemViewModel item)
    {
        PreviewItem = item;
        IsOpen = true;
    }

    [RelayCommand]
    private void ClosePreview()
    {
        IsOpen = false;
        PreviewItem = null;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using GoProMediaManager.App.ViewModels;

namespace GoProMediaManager.App;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; }
    public Grid? RootGrid { get; set; }

    public MainWindow()
    {
        InitializeComponent();

        ViewModel = App.Services.GetRequiredService<MainViewModel>();
        if (RootGrid != null)
        {
            RootGrid.DataContext = ViewModel;
        }
    }

    private void OnMediaItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is MediaItemViewModel clickedItem)
        {
            ViewModel.MediaBrowser.OnItemDoubleClicked(clickedItem);
        }
    }

    private void OnMediaGridDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (ViewModel.MediaBrowser.SelectedItem != null)
        {
            ViewModel.Preview.OpenPreview(ViewModel.MediaBrowser.SelectedItem);
        }
    }

    private void InitializeComponent()
    {
        // Handled by WinUI XAML compiler code generator when built on Windows.
    }
}

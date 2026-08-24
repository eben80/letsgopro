using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoProMediaManager.Core.Models;
using GoProMediaManager.Core.Services;

namespace GoProMediaManager.App.ViewModels;

public partial class MediaBrowserViewModel : ObservableObject
{
    private readonly MediaDiscoveryService _discoveryService;
    private readonly ThumbnailService _thumbnailService;
    private List<MediaItem> _rawMediaItems = new();

    public ObservableCollection<MediaItemViewModel> DisplayItems { get; } = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private MediaType _selectedTypeFilter = MediaType.Unknown;

    [ObservableProperty]
    private SortField _selectedSortField = SortField.Date;

    [ObservableProperty]
    private bool _sortDescending = true;

    [ObservableProperty]
    private MediaItemViewModel? _selectedItem;

    [ObservableProperty]
    private int _totalSelectedCount;

    [ObservableProperty]
    private string _totalSelectedSizeString = "0 B";

    public event EventHandler<MediaItemViewModel>? ItemDoubleClicked;

    public MediaBrowserViewModel(MediaDiscoveryService discoveryService, ThumbnailService thumbnailService)
    {
        _discoveryService = discoveryService;
        _thumbnailService = thumbnailService;
    }

    public async Task SetMediaItemsAsync(IEnumerable<MediaItem> items)
    {
        _rawMediaItems = items.ToList();
        ApplyFilterAndSort();

        // Load thumbnails asynchronously
        foreach (var vm in DisplayItems)
        {
            if (string.IsNullOrEmpty(vm.CachedThumbnailPath))
            {
                _ = LoadThumbnailAsync(vm);
            }
        }
    }

    private async Task LoadThumbnailAsync(MediaItemViewModel itemVm)
    {
        string? thumbPath = await _thumbnailService.GetOrGenerateThumbnailAsync(itemVm.Item);
        if (!string.IsNullOrEmpty(thumbPath))
        {
            itemVm.CachedThumbnailPath = thumbPath;
        }
    }

    public void ApplyFilterAndSort()
    {
        var options = new MediaFilterOptions
        {
            SearchQuery = SearchQuery,
            TypeFilter = SelectedTypeFilter,
            SortBy = SelectedSortField,
            SortDescending = SortDescending
        };

        var filtered = _discoveryService.FilterAndSort(_rawMediaItems, options);

        DisplayItems.Clear();
        foreach (var item in filtered)
        {
            var vm = new MediaItemViewModel(item);
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(MediaItemViewModel.IsSelected))
                {
                    UpdateSelectionSummary();
                }
            };
            DisplayItems.Add(vm);
        }

        UpdateSelectionSummary();
    }

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var item in DisplayItems)
        {
            item.IsSelected = true;
        }
        UpdateSelectionSummary();
    }

    [RelayCommand]
    private void DeselectAll()
    {
        foreach (var item in DisplayItems)
        {
            item.IsSelected = false;
        }
        UpdateSelectionSummary();
    }

    [RelayCommand]
    private void FilterByAll()
    {
        SelectedTypeFilter = MediaType.Unknown;
        ApplyFilterAndSort();
    }

    [RelayCommand]
    private void FilterByVideo()
    {
        SelectedTypeFilter = MediaType.Video;
        ApplyFilterAndSort();
    }

    [RelayCommand]
    private void FilterByPhoto()
    {
        SelectedTypeFilter = MediaType.Photo;
        ApplyFilterAndSort();
    }

    public void OnItemDoubleClicked(MediaItemViewModel item)
    {
        SelectedItem = item;
        ItemDoubleClicked?.Invoke(this, item);
    }

    private void UpdateSelectionSummary()
    {
        var selected = DisplayItems.Where(i => i.IsSelected).ToList();
        TotalSelectedCount = selected.Count;
        long totalBytes = selected.Sum(i => i.Item.Size);
        TotalSelectedSizeString = FormatSize(totalBytes);
    }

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

    partial void OnSearchQueryChanged(string value) => ApplyFilterAndSort();
    partial void OnSelectedTypeFilterChanged(MediaType value) => ApplyFilterAndSort();
    partial void OnSelectedSortFieldChanged(SortField value) => ApplyFilterAndSort();
    partial void OnSortDescendingChanged(bool value) => ApplyFilterAndSort();
}

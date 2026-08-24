using System;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoProMediaManager.Core.Models;

namespace GoProMediaManager.App.ViewModels;

public partial class TransferViewModel : ObservableObject
{
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private bool _isTransferring;

    [ObservableProperty]
    private double _percentComplete;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private string _currentFileName = string.Empty;

    [ObservableProperty]
    private string _speedFormatted = "0.0 MB/s";

    [ObservableProperty]
    private string _etaFormatted = "00:00";

    [ObservableProperty]
    private string _transferredSizeFormatted = "0 GB / 0 GB";

    [ObservableProperty]
    private int _processedFiles;

    [ObservableProperty]
    private int _totalFiles;

    public CancellationToken CancellationToken => _cts?.Token ?? CancellationToken.None;

    public void StartTransfer()
    {
        _cts = new CancellationTokenSource();
        IsTransferring = true;
        PercentComplete = 0;
        StatusMessage = "Preparing import...";
    }

    public void UpdateProgress(TransferProgress progress)
    {
        PercentComplete = progress.PercentComplete;
        StatusMessage = progress.StatusMessage;
        CurrentFileName = progress.CurrentFileName;
        SpeedFormatted = progress.SpeedFormatted;
        EtaFormatted = progress.EtaFormatted;
        TransferredSizeFormatted = progress.TransferredSizeFormatted;
        ProcessedFiles = progress.ProcessedFiles;
        TotalFiles = progress.TotalFiles;

        if (progress.IsCompleted || progress.IsCancelled || progress.HasErrors)
        {
            IsTransferring = false;
        }
    }

    [RelayCommand]
    private void CancelTransfer()
    {
        if (_cts != null && !_cts.IsCancellationRequested)
        {
            StatusMessage = "Cancelling transfer...";
            _cts.Cancel();
        }
    }
}

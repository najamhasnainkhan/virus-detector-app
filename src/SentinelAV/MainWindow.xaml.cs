using System.IO;
using System.Windows;
using Microsoft.Win32;
using SentinelAV.Models;
using SentinelAV.Scanning;

namespace SentinelAV;

public partial class MainWindow : Window
{
    private readonly ScanService _service = new();
    private CancellationTokenSource? _cts;

    public MainWindow()
    {
        InitializeComponent();
        RefreshHistory();
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select folder to scan" };
        if (dlg.ShowDialog() == true)
            TargetBox.Text = dlg.FolderName;
    }

    private async void Scan_Click(object sender, RoutedEventArgs e)
    {
        var target = TargetBox.Text.Trim();
        if (target.Length == 0 || (!Directory.Exists(target) && !File.Exists(target)))
        {
            MessageBox.Show(this, "Please choose an existing file or folder.", "SentinelAV",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetScanning(true);
        ResultsGrid.ItemsSource = null;
        _cts = new CancellationTokenSource();
        var progress = new Progress<ScanProgress>(p =>
            StatusText.Text = $"Scanned {p.FilesScanned} file(s), {p.ThreatsFound} threat(s) — {p.CurrentFile}");

        try
        {
            var session = await _service.RunScanAsync(target, progress, _cts.Token);
            ResultsGrid.ItemsSource = _service.Findings(session.Id);
            StatusText.Text = session.ThreatsFound > 0
                ? $"Scan complete: {session.ThreatsFound} threat(s) found in {session.FilesScanned} file(s)!"
                : $"Scan complete: no threats found in {session.FilesScanned} file(s).";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Scan cancelled.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Scan failed.";
            MessageBox.Show(this, ex.Message, "Scan failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetScanning(false);
            RefreshHistory();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void History_DoubleClick(object sender, RoutedEventArgs e)
    {
        if (HistoryGrid.SelectedItem is ScanSession s)
        {
            ResultsGrid.ItemsSource = _service.Findings(s.Id);
            StatusText.Text = $"Loaded results of scan #{s.Id} ({s.TargetPath}).";
        }
    }

    private void SetScanning(bool scanning)
    {
        ScanButton.IsEnabled = !scanning;
        CancelButton.IsEnabled = scanning;
        Progress.IsIndeterminate = scanning;
    }

    private void RefreshHistory() => HistoryGrid.ItemsSource = _service.RecentSessions();
}

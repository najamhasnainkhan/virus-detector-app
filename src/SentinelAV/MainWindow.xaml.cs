using System.IO;
using System.Windows;
using Microsoft.Win32;
using SentinelAV.Data;
using SentinelAV.Models;
using SentinelAV.Quarantine;
using SentinelAV.Scanning;

namespace SentinelAV;

public partial class MainWindow : Window
{
    private readonly ScanService _service = new();
    private readonly QuarantineService _quarantine = new();
    private readonly SettingsRepository _settings = new();
    private CancellationTokenSource? _cts;

    public MainWindow()
    {
        InitializeComponent();
        AutoQuarantineBox.IsChecked = _settings.GetBool(SettingsRepository.AutoQuarantineKey);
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
            var findings = _service.Findings(session.Id);
            string extra = "";
            if (session.ThreatsFound > 0 && AutoQuarantineBox.IsChecked == true)
            {
                int quarantined = AutoQuarantine(findings);
                extra = $" {quarantined} file(s) moved to quarantine.";
            }
            ResultsGrid.ItemsSource = findings;
            StatusText.Text = (session.ThreatsFound > 0
                ? $"Scan complete: {session.ThreatsFound} threat(s) found in {session.FilesScanned} file(s)!"
                : $"Scan complete: no threats found in {session.FilesScanned} file(s).") + extra;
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

    // ── Quarantine ────────────────────────────────────────────────────────

    private void OpenHealth_Click(object sender, RoutedEventArgs e) =>
        new HealthWindow { Owner = this }.Show();

    private void OpenRealTime_Click(object sender, RoutedEventArgs e) =>
        new RealTimeWindow { Owner = this }.Show();

    private void OpenSchedule_Click(object sender, RoutedEventArgs e) =>
        new ScheduleWindow { Owner = this }.ShowDialog();

    private void OpenQuarantine_Click(object sender, RoutedEventArgs e) =>
        new QuarantineWindow { Owner = this }.ShowDialog();

    private void AutoQuarantine_Changed(object sender, RoutedEventArgs e) =>
        _settings.SetBool(SettingsRepository.AutoQuarantineKey, AutoQuarantineBox.IsChecked == true);

    /// <summary>Quarantine all infected findings; returns count moved.</summary>
    private int AutoQuarantine(IEnumerable<ScanFinding> findings)
    {
        int count = 0;
        foreach (var f in findings.Where(f => f.Status == "Infected"))
        {
            try
            {
                if (File.Exists(f.FilePath) && !_quarantine.IsQuarantined(f.FilePath))
                {
                    _quarantine.QuarantineFile(f.FilePath, f.Detail);
                    count++;
                }
            }
            catch { /* skip files we cannot move (locked, permissions) */ }
        }
        return count;
    }

    private void QuarantineSelected_Click(object sender, RoutedEventArgs e)
    {
        var infected = ResultsGrid.SelectedItems.Cast<ScanFinding>()
            .Where(f => f.Status == "Infected").ToList();
        if (infected.Count == 0)
        {
            MessageBox.Show(this, "Select one or more infected results to quarantine.",
                "SentinelAV", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        int ok = 0;
        var errors = new List<string>();
        foreach (var f in infected)
        {
            try
            {
                if (_quarantine.IsQuarantined(f.FilePath))
                { errors.Add($"{f.FilePath} — already quarantined"); continue; }
                _quarantine.QuarantineFile(f.FilePath, f.Detail);
                ok++;
            }
            catch (Exception ex) { errors.Add($"{f.FilePath} — {ex.Message}"); }
        }
        StatusText.Text = $"{ok} file(s) moved to quarantine.";
        if (errors.Count > 0)
            MessageBox.Show(this, string.Join("\n", errors), "Some files could not be quarantined",
                MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

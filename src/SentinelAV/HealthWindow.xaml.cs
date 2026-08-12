using System.IO;
using System.Security.Principal;
using System.Windows;
using Microsoft.Win32;
using SentinelAV.Health;

namespace SentinelAV;

public partial class HealthWindow : Window
{
    private readonly HealthReportService _reports = new();
    private readonly FirewallService _firewall = new();
    private string? _reportText;

    public HealthWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshFirewall();
    }

    // ── Health report ─────────────────────────────────────────────────────

    private async void Generate_Click(object sender, RoutedEventArgs e)
    {
        GenerateButton.IsEnabled = false;
        HealthStatusText.Text = "Collecting system health data (updates check may take a moment)…";
        try
        {
            var report = await _reports.GenerateAsync();
            _reportText = _reports.ToText(report);
            ReportBox.Text = _reportText;
            StartupGrid.ItemsSource = report.StartupItems;
            SaveReportButton.IsEnabled = true;
            HealthStatusText.Text = $"Report generated at {report.GeneratedAt:T}.";
        }
        catch (Exception ex)
        {
            HealthStatusText.Text = "Report generation failed.";
            MessageBox.Show(this, ex.Message, "SentinelAV", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { GenerateButton.IsEnabled = true; }
    }

    private void SaveReport_Click(object sender, RoutedEventArgs e)
    {
        if (_reportText is null) return;
        var dlg = new SaveFileDialog
        {
            Title = "Save health report",
            FileName = $"SentinelAV-HealthReport-{DateTime.Now:yyyyMMdd-HHmm}.txt",
            Filter = "Text file (*.txt)|*.txt"
        };
        if (dlg.ShowDialog(this) == true)
        {
            File.WriteAllText(dlg.FileName, _reportText);
            HealthStatusText.Text = $"Report saved to {dlg.FileName}.";
        }
    }

    // ── Firewall ──────────────────────────────────────────────────────────

    private void RefreshFirewall_Click(object sender, RoutedEventArgs e) => RefreshFirewall();

    private void RefreshFirewall()
    {
        try
        {
            var profiles = _firewall.GetProfileStatuses();
            ProfilesList.ItemsSource = profiles;
            bool allOn = profiles.All(p => p.Enabled);
            FirewallSummary.Text = allOn
                ? "Windows Firewall is enabled on all profiles."
                : "Warning: Windows Firewall is disabled on one or more profiles!";
            EnableFirewallButton.IsEnabled = !allOn;
            RulesGrid.ItemsSource = _firewall.GetRules();
        }
        catch (Exception ex)
        {
            FirewallSummary.Text = "Firewall status unavailable: " + ex.Message;
        }
    }

    private void EnableFirewall_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _firewall.EnableAllProfiles();
            RefreshFirewall();
        }
        catch (Exception ex)
        {
            string hint = IsAdministrator() ? "" :
                "\n\nEnabling the firewall requires running SentinelAV as Administrator.";
            MessageBox.Show(this, ex.Message + hint, "Could not enable firewall",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }
}

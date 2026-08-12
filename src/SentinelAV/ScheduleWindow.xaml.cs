using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SentinelAV.Data;
using SentinelAV.Scheduling;

namespace SentinelAV;

public partial class ScheduleWindow : Window
{
    private readonly SettingsRepository _settings = new();
    private readonly ScheduledTaskService _tasks = new();
    private bool _loading = true;

    public ScheduleWindow()
    {
        InitializeComponent();
        var cfg = ScheduleConfig.Load(_settings);
        EnabledBox.IsChecked = cfg.Enabled;
        TargetBox.Text = cfg.Target;
        FrequencyBox.SelectedIndex = cfg.Frequency == "Weekly" ? 1 : 0;
        DayBox.SelectedIndex = Math.Max(0,
            new[] { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" }.ToList().IndexOf(cfg.DayOfWeek));
        TimeBox.Text = cfg.Time;
        _loading = false;
        UpdateEnabledState();
        RefreshStatus();
    }

    private void Enabled_Changed(object sender, RoutedEventArgs e) => UpdateEnabledState();
    private void Frequency_Changed(object sender, SelectionChangedEventArgs e) => UpdateEnabledState();

    private void UpdateEnabledState()
    {
        if (_loading) return;
        bool on = EnabledBox.IsChecked == true;
        TargetBox.IsEnabled = FrequencyBox.IsEnabled = TimeBox.IsEnabled = on;
        DayBox.IsEnabled = on && FrequencyBox.SelectedIndex == 1;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select folder to scan on schedule" };
        if (dlg.ShowDialog() == true) TargetBox.Text = dlg.FolderName;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var cfg = new ScheduleConfig
        {
            Enabled = EnabledBox.IsChecked == true,
            Target = TargetBox.Text.Trim(),
            Frequency = FrequencyBox.SelectedIndex == 1 ? "Weekly" : "Daily",
            DayOfWeek = (DayBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "MON",
            Time = TimeBox.Text.Trim(),
        };

        if (cfg.Enabled)
        {
            if (cfg.Target.Length == 0 || !Directory.Exists(cfg.Target))
            {
                MessageBox.Show(this, "Please choose an existing folder to scan.",
                    "SentinelAV", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!TimeSpan.TryParse(cfg.Time, out _) || cfg.Time.Length != 5)
            {
                MessageBox.Show(this, "Time must be in 24-hour HH:mm format, e.g. 21:30.",
                    "SentinelAV", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        try
        {
            cfg.Save(_settings);
            if (cfg.Enabled) _tasks.Register(cfg);
            else _tasks.Unregister();
            RefreshStatus();
            MessageBox.Show(this, cfg.Enabled
                ? "Scheduled scan saved and registered with Windows Task Scheduler."
                : "Scheduled scan disabled and removed from Windows Task Scheduler.",
                "SentinelAV", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not update scheduled task",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void RefreshStatus()
    {
        if (_tasks.IsRegistered())
        {
            var next = _tasks.NextRunTime();
            StatusText.Text = $"Task \"{ScheduledTaskService.TaskName}\" is registered." +
                              (next != null ? $" Next run: {next}." : "");
        }
        else
        {
            StatusText.Text = "No scheduled scan task is currently registered.";
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

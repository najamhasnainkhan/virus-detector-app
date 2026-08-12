using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.Win32;
using SentinelAV.Data;
using SentinelAV.RealTime;

namespace SentinelAV;

public partial class RealTimeWindow : Window
{
    private readonly SettingsRepository _settings = new();
    private readonly ObservableCollection<RealTimeEvent> _activity = new();
    private RealTimeProtectionService Service => App.RealTime;

    public RealTimeWindow()
    {
        InitializeComponent();
        ActivityGrid.ItemsSource = _activity;
        FoldersList.ItemsSource = WatchedFolders.Load(_settings);
        Service.Activity += OnActivity;
        UpdateState();
    }

    protected override void OnClosed(EventArgs e)
    {
        Service.Activity -= OnActivity;
        base.OnClosed(e);
    }

    private void OnActivity(RealTimeEvent ev) => Dispatcher.Invoke(() =>
    {
        _activity.Insert(0, ev);
        while (_activity.Count > 200) _activity.RemoveAt(_activity.Count - 1);
    });

    private void Toggle_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (Service.IsRunning)
            {
                Service.Stop();
                _settings.SetBool(SettingsRepository.RealTimeEnabledKey, false);
            }
            else
            {
                Service.Start(WatchedFolders.Load(_settings));
                _settings.SetBool(SettingsRepository.RealTimeEnabledKey, true);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Real-time protection",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        UpdateState();
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select folder to watch" };
        if (dlg.ShowDialog() != true) return;
        var folders = WatchedFolders.Load(_settings);
        if (!folders.Contains(dlg.FolderName, StringComparer.OrdinalIgnoreCase))
        {
            folders.Add(dlg.FolderName);
            WatchedFolders.Save(_settings, folders);
            FoldersList.ItemsSource = folders;
            RestartIfRunning(folders);
        }
    }

    private void RemoveFolder_Click(object sender, RoutedEventArgs e)
    {
        if (FoldersList.SelectedItem is not string folder) return;
        var folders = WatchedFolders.Load(_settings);
        folders.RemoveAll(f => string.Equals(f, folder, StringComparison.OrdinalIgnoreCase));
        WatchedFolders.Save(_settings, folders);
        FoldersList.ItemsSource = folders;
        RestartIfRunning(folders);
    }

    private void RestartIfRunning(List<string> folders)
    {
        if (!Service.IsRunning) return;
        Service.Stop();
        Service.Start(folders);
        UpdateState();
    }

    private void UpdateState()
    {
        bool on = Service.IsRunning;
        ToggleButton.Content = on ? "Disable Protection" : "Enable Protection";
        StateText.Text = on
            ? "Real-time protection is ON — new files in watched folders are scanned automatically."
            : "Real-time protection is OFF.";
    }
}

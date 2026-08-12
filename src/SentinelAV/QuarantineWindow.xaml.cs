using System.Text;
using System.Windows;
using SentinelAV.Models;
using SentinelAV.Quarantine;

namespace SentinelAV;

public partial class QuarantineWindow : Window
{
    private readonly QuarantineService _service = new();

    public QuarantineWindow()
    {
        InitializeComponent();
        Refresh();
    }

    private void Refresh()
    {
        var items = _service.GetAll();
        ItemsGrid.ItemsSource = items;
        CountText.Text = $"{items.Count} item(s) in quarantine.";
    }

    private List<QuarantineItem> Selected() =>
        ItemsGrid.SelectedItems.Cast<QuarantineItem>().ToList();

    private void ItemsGrid_SelectionChanged(object sender, RoutedEventArgs e)
    {
        bool any = ItemsGrid.SelectedItems.Count > 0;
        RestoreButton.IsEnabled = any;
        DeleteButton.IsEnabled = any;
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var report = new StringBuilder();
        int ok = 0, failed = 0;
        foreach (var item in Selected())
        {
            try
            {
                var path = _service.Restore(item);
                ok++;
                report.AppendLine(path == item.OriginalPath
                    ? $"Restored: {path}"
                    : $"Restored to fallback (original location unavailable): {path}");
            }
            catch (Exception ex)
            {
                failed++;
                report.AppendLine($"Failed: {item.OriginalPath} — {ex.Message}");
            }
        }
        Refresh();
        MessageBox.Show(this, report.ToString(), $"Restore complete — {ok} ok, {failed} failed",
            MessageBoxButton.OK, failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var items = Selected();
        var answer = MessageBox.Show(this,
            $"Permanently delete {items.Count} quarantined file(s)?\n\nThis cannot be undone.",
            "Confirm permanent delete", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        var errors = new StringBuilder();
        foreach (var item in items)
        {
            try { _service.Delete(item); }
            catch (Exception ex) { errors.AppendLine($"{item.OriginalPath} — {ex.Message}"); }
        }
        Refresh();
        if (errors.Length > 0)
            MessageBox.Show(this, errors.ToString(), "Some deletions failed",
                MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

using System.IO;
using Microsoft.Win32;

namespace SentinelAV.Health;

public record StartupItem(string Name, string Command, string Source);

/// <summary>Enumerates programs that launch at Windows startup (Run keys + Startup folders).</summary>
public class StartupItemsService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public List<StartupItem> GetStartupItems()
    {
        var items = new List<StartupItem>();
        AddRegistry(items, Registry.CurrentUser, "HKCU\\...\\Run");
        AddRegistry(items, Registry.LocalMachine, "HKLM\\...\\Run");
        AddFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "User Startup folder");
        AddFolder(items, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "Common Startup folder");
        return items.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void AddRegistry(List<StartupItem> items, RegistryKey root, string source)
    {
        try
        {
            using var key = root.OpenSubKey(RunKey);
            if (key is null) return;
            foreach (var name in key.GetValueNames())
                items.Add(new StartupItem(name, key.GetValue(name)?.ToString() ?? "", source));
        }
        catch { /* ignore inaccessible hives */ }
    }

    private static void AddFolder(List<StartupItem> items, string folder, string source)
    {
        try
        {
            if (!Directory.Exists(folder)) return;
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                var name = Path.GetFileName(file);
                if (name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                items.Add(new StartupItem(Path.GetFileNameWithoutExtension(file), file, source));
            }
        }
        catch { /* ignore */ }
    }
}

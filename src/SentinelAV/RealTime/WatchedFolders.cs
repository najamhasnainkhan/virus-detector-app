using System.IO;
using SentinelAV.Data;

namespace SentinelAV.RealTime;

/// <summary>Persists the list of folders watched by real-time protection.</summary>
public static class WatchedFolders
{
    public static string DefaultDownloads =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

    public static List<string> Load(SettingsRepository settings)
    {
        var raw = settings.Get(SettingsRepository.RealTimeFoldersKey);
        var list = string.IsNullOrWhiteSpace(raw)
            ? new List<string> { DefaultDownloads }
            : raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return list;
    }

    public static void Save(SettingsRepository settings, IEnumerable<string> folders) =>
        settings.Set(SettingsRepository.RealTimeFoldersKey, string.Join("|", folders));
}

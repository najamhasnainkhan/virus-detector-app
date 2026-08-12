using System.IO;

namespace SentinelAV.Scanning;

/// <summary>Finds a usable clamscan.exe on this machine.</summary>
public static class ClamAvLocator
{
    public static string? FindClamScan()
    {
        var candidates = new List<string>
        {
            @"C:\Program Files\ClamAV\clamscan.exe",
            @"C:\Program Files (x86)\ClamAV\clamscan.exe",
            @"C:\ClamAV\clamscan.exe"
        };

        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathVar.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            try { candidates.Add(Path.Combine(dir.Trim(), "clamscan.exe")); }
            catch { /* skip malformed PATH entries */ }
        }

        return candidates.FirstOrDefault(File.Exists);
    }
}

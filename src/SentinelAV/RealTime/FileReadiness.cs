using System.IO;

namespace SentinelAV.RealTime;

/// <summary>
/// New files (especially browser downloads) are often still being written when the
/// Created event fires. Poll until the file can be opened exclusively (or timeout).
/// </summary>
public static class FileReadiness
{
    public static async Task<bool> WaitUntilReadyAsync(
        string path, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            if (!File.Exists(path)) return false;
            try
            {
                using var fs = new FileStream(
                    path, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length > 0 || !IsLikelyPartial(path)) return true;
            }
            catch (IOException) { /* still locked / being written */ }
            catch (UnauthorizedAccessException) { /* transient during download */ }
            await Task.Delay(500, ct);
        }
        return File.Exists(path);
    }

    /// <summary>Browser temp-download files we should skip entirely.</summary>
    public static bool IsTemporaryDownload(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        return ext is ".crdownload" or ".part" or ".partial" or ".tmp" or ".download";
    }

    private static bool IsLikelyPartial(string path) => IsTemporaryDownload(path);
}

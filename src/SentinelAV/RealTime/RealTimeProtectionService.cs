using System.Collections.Concurrent;
using System.IO;
using SentinelAV.Data;
using SentinelAV.Quarantine;
using SentinelAV.Scanning;

namespace SentinelAV.RealTime;

/// <summary>
/// Watches folders (Downloads by default) with FileSystemWatcher and scans every
/// new/changed file with ClamAV as it appears. Optionally auto-quarantines threats.
/// </summary>
public class RealTimeProtectionService : IDisposable
{
    private readonly List<FileSystemWatcher> _watchers = new();
    private readonly BlockingCollection<string> _queue = new();
    private readonly ConcurrentDictionary<string, DateTime> _recentlySeen = new();
    private readonly QuarantineService _quarantine = new();
    private readonly SettingsRepository _settings = new();
    private CancellationTokenSource? _cts;
    private Task? _worker;

    public bool IsRunning { get; private set; }
    public event Action<RealTimeEvent>? Activity;

    public void Start(IEnumerable<string> folders)
    {
        if (IsRunning) return;
        var clam = ClamAvLocator.FindClamScan()
            ?? throw new InvalidOperationException(
                "ClamAV not found — real-time protection requires clamscan.exe.");

        _cts = new CancellationTokenSource();
        foreach (var folder in folders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var w = new FileSystemWatcher(folder)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            w.Created += (_, e) => Enqueue(e.FullPath);
            w.Renamed += (_, e) => Enqueue(e.FullPath);
            w.EnableRaisingEvents = true;
            _watchers.Add(w);
        }

        _worker = Task.Run(() => WorkerLoopAsync(new ClamAvScanner(clam), _cts.Token));
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning) return;
        foreach (var w in _watchers) w.Dispose();
        _watchers.Clear();
        _cts?.Cancel();
        try { _worker?.Wait(TimeSpan.FromSeconds(3)); } catch { }
        IsRunning = false;
    }

    private void Enqueue(string path)
    {
        if (FileReadiness.IsTemporaryDownload(path)) return;
        // Debounce duplicate events for the same file within 5 seconds.
        var now = DateTime.UtcNow;
        if (_recentlySeen.TryGetValue(path, out var last) && (now - last).TotalSeconds < 5)
            return;
        _recentlySeen[path] = now;
        if (_recentlySeen.Count > 500)
            foreach (var stale in _recentlySeen.Where(kv => (now - kv.Value).TotalMinutes > 5))
                _recentlySeen.TryRemove(stale.Key, out _);
        _queue.Add(path);
        Activity?.Invoke(new RealTimeEvent { FilePath = path, Status = "Detected", Detail = "New file queued for scan" });
    }

    private async Task WorkerLoopAsync(ClamAvScanner scanner, CancellationToken ct)
    {
        foreach (var path in _queue.GetConsumingEnumerable(ct))
        {
            try
            {
                if (!await FileReadiness.WaitUntilReadyAsync(path, TimeSpan.FromSeconds(30), ct))
                    continue; // vanished (renamed temp file etc.)
                await ScanOneAsync(scanner, path, ct);
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex)
            {
                Activity?.Invoke(new RealTimeEvent { FilePath = path, Status = "Error", Detail = ex.Message });
            }
        }
    }

    private async Task ScanOneAsync(ClamAvScanner scanner, string path, CancellationToken ct)
    {
        var findings = await scanner.ScanAsync(path, null, ct);
        var infected = findings.FirstOrDefault(f => f.Status == "Infected");
        if (infected == null)
        {
            Activity?.Invoke(new RealTimeEvent { FilePath = path, Status = "Clean", Detail = "No threats found" });
            return;
        }

        if (_settings.GetBool(SettingsRepository.AutoQuarantineKey) &&
            File.Exists(path) && !_quarantine.IsQuarantined(path))
        {
            _quarantine.QuarantineFile(path, infected.Detail);
            Activity?.Invoke(new RealTimeEvent { FilePath = path, Status = "Quarantined", Detail = infected.Detail });
        }
        else
        {
            Activity?.Invoke(new RealTimeEvent { FilePath = path, Status = "Infected", Detail = infected.Detail });
        }
    }

    public void Dispose()
    {
        Stop();
        _queue.Dispose();
        _cts?.Dispose();
    }
}

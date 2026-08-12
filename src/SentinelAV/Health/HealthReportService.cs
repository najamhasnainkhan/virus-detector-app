using System.Text;
using SentinelAV.Data;
using SentinelAV.Models;

namespace SentinelAV.Health;

public class HealthReport
{
    public DateTime GeneratedAt { get; init; } = DateTime.Now;
    public List<FirewallProfileStatus> Firewall { get; init; } = new();
    public List<DiskInfo> Disks { get; init; } = new();
    public MemoryInfo? Memory { get; init; }
    public double CpuUsagePercent { get; init; }
    public List<PendingUpdate>? PendingUpdates { get; init; } // null = unavailable
    public List<StartupItem> StartupItems { get; init; } = new();
    public List<ScanSession> RecentScans { get; init; } = new();
    public int QuarantinedCount { get; init; }
}

/// <summary>Aggregates all health/security data into a single report.</summary>
public class HealthReportService
{
    private readonly FirewallService _firewall = new();
    private readonly SystemInfoService _sysInfo = new();
    private readonly StartupItemsService _startup = new();
    private readonly WindowsUpdateService _updates = new();
    private readonly ScanRepository _scans = new();
    private readonly QuarantineRepository _quarantine = new();

    public async Task<HealthReport> GenerateAsync(CancellationToken ct = default)
    {
        var cpuTask = _sysInfo.GetCpuUsageAsync();
        var updatesTask = _updates.GetPendingUpdatesAsync(ct);

        var report = new HealthReport
        {
            Firewall = Safe(() => _firewall.GetProfileStatuses()) ?? new(),
            Disks = Safe(() => _sysInfo.GetDisks()) ?? new(),
            Memory = Safe(() => _sysInfo.GetMemory()),
            StartupItems = Safe(() => _startup.GetStartupItems()) ?? new(),
            RecentScans = Safe(() => _scans.GetRecentSessions(5)) ?? new(),
            QuarantinedCount = Safe(() => _quarantine.GetAll().Count),
            CpuUsagePercent = await cpuTask,
            PendingUpdates = await updatesTask
        };
        return report;
    }

    public string ToText(HealthReport r)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"SentinelAV System Health Report — {r.GeneratedAt:g}");
        sb.AppendLine(new string('=', 60));

        sb.AppendLine("\n[Firewall]");
        foreach (var p in r.Firewall)
            sb.AppendLine($"  {p.Profile,-8}: {(p.Enabled ? "Enabled" : "DISABLED")}");

        sb.AppendLine("\n[CPU / Memory]");
        sb.AppendLine($"  CPU usage : {r.CpuUsagePercent:F1} %");
        if (r.Memory is { } m)
            sb.AppendLine($"  Memory    : {m.LoadPercent}% used " +
                $"({Gb(m.TotalBytes - m.AvailableBytes)} of {Gb(m.TotalBytes)} GB)");

        sb.AppendLine("\n[Disks]");
        foreach (var d in r.Disks)
            sb.AppendLine($"  {d.Name} ({d.Format}) — {d.UsedPercent:F0}% used, {Gb((ulong)d.FreeBytes)} GB free of {Gb((ulong)d.TotalBytes)} GB");

        sb.AppendLine("\n[Pending Windows Updates]");
        if (r.PendingUpdates is null)
            sb.AppendLine("  (Windows Update information unavailable)");
        else if (r.PendingUpdates.Count == 0)
            sb.AppendLine("  None — system is up to date.");
        else
            foreach (var u in r.PendingUpdates)
                sb.AppendLine($"  [{u.Severity}] {u.Title}");

        sb.AppendLine($"\n[Startup Items] ({r.StartupItems.Count})");
        foreach (var s in r.StartupItems)
            sb.AppendLine($"  {s.Name} — {s.Command}  ({s.Source})");

        sb.AppendLine($"\n[Recent Scans] (quarantined files: {r.QuarantinedCount})");
        if (r.RecentScans.Count == 0) sb.AppendLine("  No scans recorded yet.");
        foreach (var s in r.RecentScans)
            sb.AppendLine($"  {s.StartedUtc:g} — {s.TargetPath}: {s.FilesScanned} files, {s.ThreatsFound} threats ({s.Status})");

        return sb.ToString();
    }

    private static string Gb(ulong bytes) => (bytes / 1073741824.0).ToString("F1");
    private static T? Safe<T>(Func<T> f) { try { return f(); } catch { return default; } }
}

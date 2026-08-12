using System.IO;
using SentinelAV.Data;
using SentinelAV.Quarantine;
using SentinelAV.Scanning;

namespace SentinelAV.Scheduling;

/// <summary>
/// Headless scan executed when the app is launched by Task Scheduler
/// with the --scheduled-scan argument. Results are stored in the normal
/// scan history; auto-quarantine honours the user's setting.
/// </summary>
public class ScheduledScanRunner
{
    public async Task<int> RunAsync()
    {
        var settings = new SettingsRepository();
        var cfg = ScheduleConfig.Load(settings);

        if (!cfg.Enabled || cfg.Target.Length == 0) return 0;
        if (!Directory.Exists(cfg.Target) && !File.Exists(cfg.Target)) return 1;

        var service = new ScanService();
        var session = await service.RunScanAsync(cfg.Target, null, CancellationToken.None);

        if (session.ThreatsFound > 0 && settings.GetBool(SettingsRepository.AutoQuarantineKey))
        {
            var quarantine = new QuarantineService();
            foreach (var f in service.Findings(session.Id).Where(f => f.Status == "Infected"))
            {
                try
                {
                    if (File.Exists(f.FilePath) && !quarantine.IsQuarantined(f.FilePath))
                        quarantine.QuarantineFile(f.FilePath, f.Detail);
                }
                catch { /* locked / permission issues: leave in place */ }
            }
        }
        return 0;
    }
}

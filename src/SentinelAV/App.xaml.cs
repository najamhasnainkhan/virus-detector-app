using System.Windows;
using SentinelAV.Data;
using SentinelAV.RealTime;
using SentinelAV.Scheduling;

namespace SentinelAV;

public partial class App : Application
{
    /// <summary>App-wide real-time protection service (survives window open/close).</summary>
    public static RealTimeProtectionService RealTime { get; } = new();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Database.Initialize();

        // Headless mode: launched by Windows Task Scheduler.
        if (e.Args.Contains("--scheduled-scan"))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            int code = 1;
            try { code = await new ScheduledScanRunner().RunAsync(); }
            catch { /* recorded as a failed session in scan history */ }
            Shutdown(code);
            return;
        }

        // Resume real-time protection if the user left it enabled.
        var settings = new SettingsRepository();
        if (settings.GetBool(SettingsRepository.RealTimeEnabledKey))
        {
            try { RealTime.Start(WatchedFolders.Load(settings)); }
            catch { /* ClamAV missing — user can re-enable from the Real-Time window */ }
        }

        new MainWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        RealTime.Dispose();
        base.OnExit(e);
    }
}

using System.Diagnostics;

namespace SentinelAV.Scheduling;

/// <summary>Registers/removes the SentinelAV scheduled scan via schtasks.exe (Windows Task Scheduler).</summary>
public class ScheduledTaskService
{
    public const string TaskName = "SentinelAV Scheduled Scan";

    /// <summary>Creates or replaces the scheduled task from the given config.</summary>
    public void Register(ScheduleConfig cfg)
    {
        string exe = Environment.ProcessPath
            ?? throw new InvalidOperationException("Cannot determine SentinelAV executable path.");
        string action = $"\\\"{exe}\\\" --scheduled-scan";

        string schedule = cfg.Frequency == "Weekly"
            ? $"/SC WEEKLY /D {cfg.DayOfWeek}"
            : "/SC DAILY";

        string args = $"/Create /F /TN \"{TaskName}\" {schedule} /ST {cfg.Time} /TR \"{action}\"";
        RunSchtasks(args);
    }

    /// <summary>Removes the scheduled task if it exists.</summary>
    public void Unregister()
    {
        if (IsRegistered())
            RunSchtasks($"/Delete /F /TN \"{TaskName}\"");
    }

    public bool IsRegistered()
    {
        var (code, _, _) = Run($"/Query /TN \"{TaskName}\"");
        return code == 0;
    }

    /// <summary>Human-readable next run time from Task Scheduler, or null.</summary>
    public string? NextRunTime()
    {
        var (code, stdout, _) = Run($"/Query /TN \"{TaskName}\" /FO LIST");
        if (code != 0) return null;
        foreach (var line in stdout.Split('\n'))
        {
            var t = line.Trim();
            if (t.StartsWith("Next Run Time:", StringComparison.OrdinalIgnoreCase))
                return t["Next Run Time:".Length..].Trim();
        }
        return null;
    }

    private static void RunSchtasks(string args)
    {
        var (code, _, stderr) = Run(args);
        if (code != 0)
            throw new InvalidOperationException(
                $"schtasks failed (exit {code}): {stderr.Trim()}");
    }

    private static (int Code, string StdOut, string StdErr) Run(string args)
    {
        var psi = new ProcessStartInfo("schtasks.exe", args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var p = Process.Start(psi)!;
        string stdout = p.StandardOutput.ReadToEnd();
        string stderr = p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, stdout, stderr);
    }
}

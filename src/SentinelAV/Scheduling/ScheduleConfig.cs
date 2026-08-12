using SentinelAV.Data;

namespace SentinelAV.Scheduling;

/// <summary>Scheduled-scan configuration persisted in the Settings table.</summary>
public class ScheduleConfig
{
    public const string EnabledKey = "Schedule.Enabled";
    public const string FrequencyKey = "Schedule.Frequency";   // Daily | Weekly
    public const string DayOfWeekKey = "Schedule.DayOfWeek";   // MON..SUN (weekly only)
    public const string TimeKey = "Schedule.Time";             // HH:mm
    public const string TargetKey = "Schedule.Target";         // path to scan

    public bool Enabled { get; set; }
    public string Frequency { get; set; } = "Daily";
    public string DayOfWeek { get; set; } = "MON";
    public string Time { get; set; } = "12:00";
    public string Target { get; set; } = "";

    public static ScheduleConfig Load(SettingsRepository settings) => new()
    {
        Enabled = settings.GetBool(EnabledKey),
        Frequency = settings.Get(FrequencyKey) ?? "Daily",
        DayOfWeek = settings.Get(DayOfWeekKey) ?? "MON",
        Time = settings.Get(TimeKey) ?? "12:00",
        Target = settings.Get(TargetKey) ?? "",
    };

    public void Save(SettingsRepository settings)
    {
        settings.SetBool(EnabledKey, Enabled);
        settings.Set(FrequencyKey, Frequency);
        settings.Set(DayOfWeekKey, DayOfWeek);
        settings.Set(TimeKey, Time);
        settings.Set(TargetKey, Target);
    }
}

namespace SentinelAV.RealTime;

/// <summary>A single real-time protection activity entry (shown in the activity log).</summary>
public class RealTimeEvent
{
    public DateTime Time { get; init; } = DateTime.Now;
    public string FilePath { get; init; } = "";
    /// <summary>Detected | Clean | Infected | Quarantined | Error</summary>
    public string Status { get; init; } = "";
    public string Detail { get; init; } = "";
}

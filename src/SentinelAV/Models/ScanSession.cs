namespace SentinelAV.Models;

/// <summary>A single scan run over a selected file or folder.</summary>
public class ScanSession
{
    public long Id { get; set; }
    public string TargetPath { get; set; } = "";
    public DateTime StartedUtc { get; set; }
    public DateTime? FinishedUtc { get; set; }
    public int FilesScanned { get; set; }
    public int ThreatsFound { get; set; }
    public int Errors { get; set; }
    /// <summary>Running | Completed | Failed | Cancelled</summary>
    public string Status { get; set; } = "Running";
}

namespace SentinelAV.Models;

/// <summary>A file moved into the quarantine vault.</summary>
public class QuarantineItem
{
    public long Id { get; set; }
    public string OriginalPath { get; set; } = "";
    /// <summary>Obfuscated file name inside the quarantine folder.</summary>
    public string StoredName { get; set; } = "";
    public string ThreatName { get; set; } = "";
    public long SizeBytes { get; set; }
    public DateTime QuarantinedUtc { get; set; }
}

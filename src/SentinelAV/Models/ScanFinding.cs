namespace SentinelAV.Models;

/// <summary>One scanned file result within a scan session.</summary>
public class ScanFinding
{
    public long Id { get; set; }
    public long SessionId { get; set; }
    public string FilePath { get; set; } = "";
    /// <summary>Clean | Infected | Error</summary>
    public string Status { get; set; } = "Clean";
    /// <summary>Signature/threat name when infected, or error detail.</summary>
    public string Detail { get; set; } = "";
}

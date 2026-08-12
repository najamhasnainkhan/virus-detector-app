using SentinelAV.Data;
using SentinelAV.Models;

namespace SentinelAV.Scanning;

/// <summary>Orchestrates a scan: runs ClamAV and persists session + findings.</summary>
public class ScanService
{
    private readonly ScanRepository _repo = new();

    public async Task<ScanSession> RunScanAsync(
        string targetPath,
        IProgress<ScanProgress>? progress,
        CancellationToken ct)
    {
        var clam = ClamAvLocator.FindClamScan()
            ?? throw new InvalidOperationException(
                "ClamAV not found. Install ClamAV for Windows (https://www.clamav.net) " +
                "and ensure clamscan.exe is in C:\\Program Files\\ClamAV or on PATH.");

        long sessionId = _repo.CreateSession(targetPath);
        try
        {
            var scanner = new ClamAvScanner(clam);
            var findings = await scanner.ScanAsync(targetPath, progress, ct);

            int threats = findings.Count(f => f.Status == "Infected");
            int errors = findings.Count(f => f.Status == "Error");

            _repo.AddFindings(sessionId, findings);
            _repo.CompleteSession(sessionId, "Completed", findings.Count, threats, errors);
        }
        catch (OperationCanceledException)
        {
            _repo.CompleteSession(sessionId, "Cancelled", 0, 0, 0);
            throw;
        }
        catch
        {
            _repo.CompleteSession(sessionId, "Failed", 0, 0, 0);
            throw;
        }

        return _repo.GetRecentSessions(1).First(s => s.Id == sessionId);
    }

    public List<ScanSession> RecentSessions() => _repo.GetRecentSessions();
    public List<ScanFinding> Findings(long sessionId) => _repo.GetFindings(sessionId);
}

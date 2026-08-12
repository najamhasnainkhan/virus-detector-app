using System.Diagnostics;
using System.IO;
using SentinelAV.Models;

namespace SentinelAV.Scanning;

/// <summary>
/// Runs ClamAV's clamscan.exe against a file or directory and parses its output.
/// Output lines look like:
///   C:\path\file.exe: Win.Trojan.Foo-1 FOUND
///   C:\path\file.txt: OK
/// </summary>
public class ClamAvScanner
{
    private readonly string _clamScanPath;

    public ClamAvScanner(string clamScanPath) => _clamScanPath = clamScanPath;

    public async Task<List<ScanFinding>> ScanAsync(
        string targetPath,
        IProgress<ScanProgress>? progress,
        CancellationToken ct)
    {
        var findings = new List<ScanFinding>();
        int scanned = 0, threats = 0;

        var psi = new ProcessStartInfo
        {
            FileName = _clamScanPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("--recursive");
        psi.ArgumentList.Add("--stdout");
        psi.ArgumentList.Add("--no-summary");
        psi.ArgumentList.Add(targetPath);

        using var proc = new Process { StartInfo = psi };
        if (!proc.Start())
            throw new InvalidOperationException("Failed to start clamscan.");

        using var reg = ct.Register(() => { try { proc.Kill(true); } catch { } });

        var errTask = proc.StandardError.ReadToEndAsync(ct);

        string? line;
        while ((line = await proc.StandardOutput.ReadLineAsync(ct)) != null)
        {
            var f = ParseLine(line);
            if (f == null) continue;
            findings.Add(f);
            scanned++;
            if (f.Status == "Infected") threats++;
            progress?.Report(new ScanProgress(scanned, threats, f.FilePath));
        }

        await proc.WaitForExitAsync(ct);
        ct.ThrowIfCancellationRequested();

        // Exit codes: 0 = clean, 1 = virus found, 2+ = error.
        if (proc.ExitCode >= 2)
        {
            var err = (await errTask).Trim();
            throw new InvalidOperationException(
                $"clamscan exited with code {proc.ExitCode}. {err}");
        }

        return findings;
    }

    internal static ScanFinding? ParseLine(string line)
    {
        line = line.Trim();
        if (line.Length == 0) return null;

        // Split on the LAST ": " so drive letters (C:\...) survive.
        int idx = line.LastIndexOf(": ", StringComparison.Ordinal);
        if (idx <= 0) return null;

        var path = line[..idx];
        var result = line[(idx + 2)..].Trim();

        if (result == "OK")
            return new ScanFinding { FilePath = path, Status = "Clean" };
        if (result.EndsWith(" FOUND", StringComparison.Ordinal))
            return new ScanFinding
            {
                FilePath = path,
                Status = "Infected",
                Detail = result[..^" FOUND".Length].Trim()
            };
        if (result.EndsWith("ERROR", StringComparison.Ordinal) ||
            result.StartsWith("Can't", StringComparison.OrdinalIgnoreCase))
            return new ScanFinding { FilePath = path, Status = "Error", Detail = result };

        return null; // informational noise
    }
}

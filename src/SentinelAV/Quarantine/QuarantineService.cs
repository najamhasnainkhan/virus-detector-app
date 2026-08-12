using System.IO;
using SentinelAV.Data;
using SentinelAV.Models;

namespace SentinelAV.Quarantine;

/// <summary>
/// Moves flagged files into an obfuscated vault (XOR-encoded, random name)
/// and restores/deletes them. Metadata lives in SQLite.
/// </summary>
public class QuarantineService
{
    private const byte XorKey = 0xA5;
    private readonly QuarantineRepository _repo = new();

    public static string QuarantineDir { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SentinelAV", "Quarantine");

    public List<QuarantineItem> GetAll() => _repo.GetAll();
    public bool IsQuarantined(string originalPath) => _repo.IsQuarantined(originalPath);

    /// <summary>Move a flagged file into the vault. Returns the created item.</summary>
    public QuarantineItem QuarantineFile(string filePath, string threatName)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("File no longer exists.", filePath);

        Directory.CreateDirectory(QuarantineDir);
        var storedName = Guid.NewGuid().ToString("N") + ".qtn";
        var storedPath = Path.Combine(QuarantineDir, storedName);
        long size = new FileInfo(filePath).Length;

        XorCopy(filePath, storedPath);
        try
        {
            File.SetAttributes(filePath, FileAttributes.Normal);
            File.Delete(filePath);
        }
        catch
        {
            File.Delete(storedPath); // roll back vault copy
            throw;
        }

        var item = new QuarantineItem
        {
            OriginalPath = filePath,
            StoredName = storedName,
            ThreatName = threatName,
            SizeBytes = size,
            QuarantinedUtc = DateTime.UtcNow
        };
        item.Id = _repo.Add(item);
        return item;
    }

    /// <summary>
    /// Restore a quarantined file. If the original path is occupied or its folder
    /// is missing, restores to the fallback directory instead. Returns the path restored to.
    /// </summary>
    public string Restore(QuarantineItem item, string? fallbackDir = null)
    {
        var storedPath = Path.Combine(QuarantineDir, item.StoredName);
        if (!File.Exists(storedPath))
            throw new FileNotFoundException("Quarantined data is missing from the vault.", storedPath);

        var target = ResolveRestorePath(item.OriginalPath, fallbackDir);
        XorCopy(storedPath, target);
        File.Delete(storedPath);
        _repo.Remove(item.Id);
        return target;
    }

    /// <summary>Permanently delete a quarantined file (caller must confirm first).</summary>
    public void Delete(QuarantineItem item)
    {
        var storedPath = Path.Combine(QuarantineDir, item.StoredName);
        if (File.Exists(storedPath))
            File.Delete(storedPath);
        _repo.Remove(item.Id);
    }

    /// <summary>Default fallback restore folder: Desktop\SentinelAV-Restored.</summary>
    public static string DefaultFallbackDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        "SentinelAV-Restored");

    private static string ResolveRestorePath(string originalPath, string? fallbackDir)
    {
        var dir = Path.GetDirectoryName(originalPath);
        var fileName = Path.GetFileName(originalPath);

        // Original folder exists and path is free — restore in place.
        if (dir is not null && Directory.Exists(dir) && !File.Exists(originalPath))
            return originalPath;

        // Conflict or missing folder — use fallback location with a unique name.
        var fb = fallbackDir ?? DefaultFallbackDir;
        Directory.CreateDirectory(fb);
        var candidate = Path.Combine(fb, fileName);
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var ext = Path.GetExtension(fileName);
        for (int i = 1; File.Exists(candidate); i++)
            candidate = Path.Combine(fb, $"{stem} ({i}){ext}");
        return candidate;
    }

    private static void XorCopy(string source, string destination)
    {
        using var input = File.OpenRead(source);
        using var output = File.Create(destination);
        var buffer = new byte[81920];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            for (int i = 0; i < read; i++) buffer[i] ^= XorKey;
            output.Write(buffer, 0, read);
        }
    }
}

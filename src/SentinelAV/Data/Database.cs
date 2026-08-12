using System.IO;
using Microsoft.Data.Sqlite;

namespace SentinelAV.Data;

public static class Database
{
    public static string DbPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SentinelAV", "sentinel.db");

    public static SqliteConnection Open()
    {
        var conn = new SqliteConnection($"Data Source={DbPath}");
        conn.Open();
        return conn;
    }

    public static void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        using var conn = Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS ScanSessions (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TargetPath TEXT NOT NULL,
                StartedUtc TEXT NOT NULL,
                FinishedUtc TEXT NULL,
                FilesScanned INTEGER NOT NULL DEFAULT 0,
                ThreatsFound INTEGER NOT NULL DEFAULT 0,
                Errors INTEGER NOT NULL DEFAULT 0,
                Status TEXT NOT NULL DEFAULT 'Running'
            );
            CREATE TABLE IF NOT EXISTS ScanFindings (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SessionId INTEGER NOT NULL REFERENCES ScanSessions(Id),
                FilePath TEXT NOT NULL,
                Status TEXT NOT NULL,
                Detail TEXT NOT NULL DEFAULT ''
            );
            CREATE INDEX IF NOT EXISTS IX_Findings_Session ON ScanFindings(SessionId);
            CREATE TABLE IF NOT EXISTS QuarantineItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                OriginalPath TEXT NOT NULL,
                StoredName TEXT NOT NULL UNIQUE,
                ThreatName TEXT NOT NULL DEFAULT '',
                SizeBytes INTEGER NOT NULL DEFAULT 0,
                QuarantinedUtc TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Settings (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }
}

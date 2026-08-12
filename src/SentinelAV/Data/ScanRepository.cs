using Microsoft.Data.Sqlite;
using SentinelAV.Models;

namespace SentinelAV.Data;

public class ScanRepository
{
    public long CreateSession(string targetPath)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ScanSessions (TargetPath, StartedUtc, Status) VALUES ($p, $t, 'Running'); SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$p", targetPath);
        cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
        return (long)cmd.ExecuteScalar()!;
    }

    public void CompleteSession(long id, string status, int scanned, int threats, int errors)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE ScanSessions SET FinishedUtc=$f, Status=$s, FilesScanned=$n,
                ThreatsFound=$th, Errors=$e WHERE Id=$id
            """;
        cmd.Parameters.AddWithValue("$f", DateTime.UtcNow.ToString("o"));
        cmd.Parameters.AddWithValue("$s", status);
        cmd.Parameters.AddWithValue("$n", scanned);
        cmd.Parameters.AddWithValue("$th", threats);
        cmd.Parameters.AddWithValue("$e", errors);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public void AddFindings(long sessionId, IEnumerable<ScanFinding> findings)
    {
        using var conn = Database.Open();
        using var tx = conn.BeginTransaction();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO ScanFindings (SessionId, FilePath, Status, Detail) VALUES ($s, $f, $st, $d)";
        var pS = cmd.Parameters.Add("$s", SqliteType.Integer);
        var pF = cmd.Parameters.Add("$f", SqliteType.Text);
        var pSt = cmd.Parameters.Add("$st", SqliteType.Text);
        var pD = cmd.Parameters.Add("$d", SqliteType.Text);
        foreach (var f in findings)
        {
            pS.Value = sessionId; pF.Value = f.FilePath; pSt.Value = f.Status; pD.Value = f.Detail;
            cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }

    public List<ScanSession> GetRecentSessions(int limit = 20)
    {
        var list = new List<ScanSession>();
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, TargetPath, StartedUtc, FinishedUtc, FilesScanned, ThreatsFound, Errors, Status FROM ScanSessions ORDER BY Id DESC LIMIT $l";
        cmd.Parameters.AddWithValue("$l", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ScanSession
            {
                Id = r.GetInt64(0),
                TargetPath = r.GetString(1),
                StartedUtc = DateTime.Parse(r.GetString(2)).ToLocalTime(),
                FinishedUtc = r.IsDBNull(3) ? null : DateTime.Parse(r.GetString(3)).ToLocalTime(),
                FilesScanned = r.GetInt32(4),
                ThreatsFound = r.GetInt32(5),
                Errors = r.GetInt32(6),
                Status = r.GetString(7)
            });
        }
        return list;
    }

    public List<ScanFinding> GetFindings(long sessionId, bool threatsOnly = false)
    {
        var list = new List<ScanFinding>();
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, SessionId, FilePath, Status, Detail FROM ScanFindings WHERE SessionId=$s"
            + (threatsOnly ? " AND Status <> 'Clean'" : "");
        cmd.Parameters.AddWithValue("$s", sessionId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ScanFinding
            {
                Id = r.GetInt64(0), SessionId = r.GetInt64(1),
                FilePath = r.GetString(2), Status = r.GetString(3), Detail = r.GetString(4)
            });
        }
        return list;
    }
}

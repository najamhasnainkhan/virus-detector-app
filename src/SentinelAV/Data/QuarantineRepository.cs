using SentinelAV.Models;

namespace SentinelAV.Data;

public class QuarantineRepository
{
    public long Add(QuarantineItem item)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO QuarantineItems (OriginalPath, StoredName, ThreatName, SizeBytes, QuarantinedUtc)
            VALUES ($o, $s, $t, $z, $q); SELECT last_insert_rowid();
            """;
        cmd.Parameters.AddWithValue("$o", item.OriginalPath);
        cmd.Parameters.AddWithValue("$s", item.StoredName);
        cmd.Parameters.AddWithValue("$t", item.ThreatName);
        cmd.Parameters.AddWithValue("$z", item.SizeBytes);
        cmd.Parameters.AddWithValue("$q", item.QuarantinedUtc.ToString("o"));
        return (long)cmd.ExecuteScalar()!;
    }

    public void Remove(long id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM QuarantineItems WHERE Id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public List<QuarantineItem> GetAll()
    {
        var list = new List<QuarantineItem>();
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Id, OriginalPath, StoredName, ThreatName, SizeBytes, QuarantinedUtc " +
                          "FROM QuarantineItems ORDER BY Id DESC";
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new QuarantineItem
            {
                Id = r.GetInt64(0),
                OriginalPath = r.GetString(1),
                StoredName = r.GetString(2),
                ThreatName = r.GetString(3),
                SizeBytes = r.GetInt64(4),
                QuarantinedUtc = DateTime.Parse(r.GetString(5)).ToLocalTime()
            });
        }
        return list;
    }

    public bool IsQuarantined(string originalPath)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM QuarantineItems WHERE OriginalPath=$p";
        cmd.Parameters.AddWithValue("$p", originalPath);
        return (long)cmd.ExecuteScalar()! > 0;
    }
}

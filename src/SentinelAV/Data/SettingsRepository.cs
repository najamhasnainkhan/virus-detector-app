namespace SentinelAV.Data;

/// <summary>Simple key/value app settings stored in SQLite.</summary>
public class SettingsRepository
{
    public const string AutoQuarantineKey = "AutoQuarantine";
    public const string RealTimeEnabledKey = "RealTimeEnabled";
    public const string RealTimeFoldersKey = "RealTimeFolders";

    public string? Get(string key)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Value FROM Settings WHERE Key=$k";
        cmd.Parameters.AddWithValue("$k", key);
        return cmd.ExecuteScalar() as string;
    }

    public void Set(string key, string value)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Settings (Key, Value) VALUES ($k, $v) " +
                          "ON CONFLICT(Key) DO UPDATE SET Value=$v";
        cmd.Parameters.AddWithValue("$k", key);
        cmd.Parameters.AddWithValue("$v", value);
        cmd.ExecuteNonQuery();
    }

    public bool GetBool(string key, bool defaultValue = false) =>
        Get(key) is string s ? s == "1" : defaultValue;

    public void SetBool(string key, bool value) => Set(key, value ? "1" : "0");
}

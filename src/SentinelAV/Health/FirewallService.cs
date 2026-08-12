using System.Runtime.InteropServices;

namespace SentinelAV.Health;

public record FirewallProfileStatus(string Profile, bool Enabled);
public record FirewallRuleInfo(string Name, string Direction, string Action, bool Enabled, string Protocol);

/// <summary>Wraps the native Windows Firewall (HNetCfg.FwPolicy2 COM API).</summary>
public class FirewallService
{
    private static readonly (int Type, string Name)[] Profiles =
        { (1, "Domain"), (2, "Private"), (4, "Public") };

    private static dynamic CreatePolicy()
    {
        var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2")
            ?? throw new InvalidOperationException("Windows Firewall COM API not available.");
        return Activator.CreateInstance(type)!;
    }

    public List<FirewallProfileStatus> GetProfileStatuses()
    {
        dynamic policy = CreatePolicy();
        var list = new List<FirewallProfileStatus>();
        foreach (var (t, name) in Profiles)
            list.Add(new FirewallProfileStatus(name, (bool)policy.FirewallEnabled[t]));
        Marshal.ReleaseComObject(policy);
        return list;
    }

    public bool IsFullyEnabled() => GetProfileStatuses().All(p => p.Enabled);

    /// <summary>Enables the firewall for all profiles. Requires administrator rights.</summary>
    public void EnableAllProfiles()
    {
        dynamic policy = CreatePolicy();
        try
        {
            foreach (var (t, _) in Profiles)
                policy.FirewallEnabled[t] = true;
        }
        finally { Marshal.ReleaseComObject(policy); }
    }

    /// <summary>Returns enabled inbound/outbound rules (basic visibility).</summary>
    public List<FirewallRuleInfo> GetRules(int limit = 500)
    {
        dynamic policy = CreatePolicy();
        var list = new List<FirewallRuleInfo>();
        try
        {
            foreach (dynamic rule in policy.Rules)
            {
                if (list.Count >= limit) break;
                list.Add(new FirewallRuleInfo(
                    (string)(rule.Name ?? "(unnamed)"),
                    (int)rule.Direction == 1 ? "Inbound" : "Outbound",
                    (int)rule.Action == 1 ? "Allow" : "Block",
                    (bool)rule.Enabled,
                    ProtocolName((int)rule.Protocol)));
            }
        }
        finally { Marshal.ReleaseComObject(policy); }
        return list;
    }

    private static string ProtocolName(int p) => p switch
    {
        1 => "ICMPv4", 6 => "TCP", 17 => "UDP", 58 => "ICMPv6", 256 => "Any", _ => p.ToString()
    };
}

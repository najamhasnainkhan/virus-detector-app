using System.Runtime.InteropServices;

namespace SentinelAV.Health;

public record PendingUpdate(string Title, string Severity);

/// <summary>Queries pending Windows updates via the WUA COM API (Microsoft.Update.Session).</summary>
public class WindowsUpdateService
{
    /// <summary>
    /// Searches for updates that are not yet installed. Can take 10–60s;
    /// returns null if the Windows Update service/API is unavailable.
    /// </summary>
    public Task<List<PendingUpdate>?> GetPendingUpdatesAsync(CancellationToken ct = default) =>
        Task.Run<List<PendingUpdate>?>(() =>
        {
            dynamic? session = null;
            try
            {
                var type = Type.GetTypeFromProgID("Microsoft.Update.Session");
                if (type is null) return null;
                session = Activator.CreateInstance(type)!;
                dynamic searcher = session.CreateUpdateSearcher();
                searcher.Online = false; // use cached results; fast and offline-safe
                dynamic result = searcher.Search("IsInstalled=0 and IsHidden=0");

                var list = new List<PendingUpdate>();
                foreach (dynamic update in result.Updates)
                {
                    ct.ThrowIfCancellationRequested();
                    list.Add(new PendingUpdate(
                        (string)update.Title,
                        (string?)(update.MsrcSeverity as string) ?? "Unspecified"));
                }
                return list;
            }
            catch (OperationCanceledException) { throw; }
            catch { return null; }
            finally
            {
                if (session is not null) Marshal.ReleaseComObject(session);
            }
        }, ct);
}

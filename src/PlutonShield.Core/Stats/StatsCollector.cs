using System.Collections.Concurrent;
using System.Text.Json;
using PlutonShield.Core.Logging;

namespace PlutonShield.Core.Stats;

/// <summary>One line of the filtering log. Kept in memory only.</summary>
/// <param name="Page">The host of the page that made the request; empty when it is not known or is the request itself.</param>
/// <param name="CanAllow">False for what the log cannot let through (the adult-content filter has its own switch).</param>
public sealed record BlockedEntry(DateTime Time, string Host, string Type, string Action, string Page = "", bool CanAllow = true);

public sealed record StatsSnapshot(
    long Requests,
    long Blocked,
    long Redirected,
    long Rewritten,
    long PagesCleaned,
    long TotalBlockedEver,
    DateTime Since,
    IReadOnlyList<KeyValuePair<string, long>> TopHosts,
    IReadOnlyList<BlockedEntry> Recent,
    long PopupsBlocked);

/// <summary>Thread-safe counters for this run, plus a lifetime total that is saved to disk.</summary>
public sealed class StatsCollector
{
    private const int MaxHosts = 5000;
    private const int MaxRecent = 100;

    private readonly string _file;
    private readonly ConcurrentDictionary<string, long> _hosts = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<BlockedEntry> _recent = new();
    private long _requests;
    private long _blocked;
    private long _redirected;
    private long _rewritten;
    private long _pagesCleaned;
    private long _popups;
    private long _lifetimeBlocked;
    private DateTime _since = DateTime.Now;

    public StatsCollector(string file)
    {
        _file = file;
        try
        {
            if (File.Exists(file))
            {
                var saved = JsonSerializer.Deserialize<Persisted>(File.ReadAllText(file));
                if (saved is not null)
                {
                    _lifetimeBlocked = saved.TotalBlocked;
                    _since = saved.Since;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"stats could not be read: {ex.Message}");
        }
    }

    public void OnRequest() => Interlocked.Increment(ref _requests);

    public void OnBlocked(string host, string type, string page = "", bool canAllow = true)
    {
        Interlocked.Increment(ref _blocked);
        Interlocked.Increment(ref _lifetimeBlocked);
        Note(host, type, "block", page, canAllow);
    }

    public void OnRedirected(string host, string type, string page = "")
    {
        Interlocked.Increment(ref _redirected);
        Interlocked.Increment(ref _lifetimeBlocked);
        Note(host, type, "redirect", page);
    }

    public void OnPopupBlocked(string host, string page = "")
    {
        Interlocked.Increment(ref _popups);
        Interlocked.Increment(ref _blocked);
        Interlocked.Increment(ref _lifetimeBlocked);
        Note(host, "popup", "block", page);
    }

    public void OnRewritten() => Interlocked.Increment(ref _rewritten);

    public void OnPageCleaned() => Interlocked.Increment(ref _pagesCleaned);

    private void Note(string host, string type, string action, string page = "", bool canAllow = true)
    {
        if (_hosts.Count < MaxHosts || _hosts.ContainsKey(host))
        {
            _hosts.AddOrUpdate(host, 1, (_, n) => n + 1);
        }

        _recent.Enqueue(new BlockedEntry(DateTime.Now, host, type, action, page == host ? "" : page, canAllow));
        while (_recent.Count > MaxRecent && _recent.TryDequeue(out _))
        {
        }
    }

    public StatsSnapshot Snapshot() => new(
        Interlocked.Read(ref _requests),
        Interlocked.Read(ref _blocked),
        Interlocked.Read(ref _redirected),
        Interlocked.Read(ref _rewritten),
        Interlocked.Read(ref _pagesCleaned),
        Interlocked.Read(ref _lifetimeBlocked),
        _since,
        _hosts.OrderByDescending(kv => kv.Value).Take(10).ToList(),
        _recent.Reverse().ToList(),
        Interlocked.Read(ref _popups));

    /// <summary>Writes the lifetime total. Called from time to time and when the app closes.</summary>
    public void Flush()
    {
        try
        {
            var tmp = _file + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(new Persisted(Interlocked.Read(ref _lifetimeBlocked), _since)));
            File.Move(tmp, _file, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Warn($"stats could not be saved: {ex.Message}");
        }
    }

    private sealed record Persisted(long TotalBlocked, DateTime Since);
}

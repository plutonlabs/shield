using PlutonShield.Core.Settings;

namespace PlutonShield.Core.Proxy;

/// <summary>
/// What the person let through from the filtering log. Two kinds: a blocked domain (requests to it pass, from any page),
/// and a site (nothing is blocked or changed on its pages). Neither lifts the adult-content filter, which has its own switch.
/// </summary>
public static class AllowList
{
    public const int MaxEntries = 1000;

    /// <param name="requestHost">The host the request goes to.</param>
    /// <param name="pageHost">The host of the page that makes it (the same as the request's for a page itself).</param>
    public static bool Allows(AppSettings settings, string requestHost, string pageHost) =>
        HostRules.IsExcluded(requestHost, settings.AllowedHosts) || HostRules.IsExcluded(pageHost, settings.AllowedSites);

    /// <summary>The name a site is saved under: "www.example.com" and "example.com" are one site.</summary>
    public static string SiteOf(string host)
    {
        host = HostRules.Normalize(host);
        return host.StartsWith("www.", StringComparison.Ordinal) && host.IndexOf('.', 4) > 0 ? host[4..] : host;
    }

    public static void AllowHost(AppSettings settings, string host) => Add(settings.AllowedHosts, HostRules.Normalize(host));

    public static void AllowSite(AppSettings settings, string host) => Add(settings.AllowedSites, SiteOf(host));

    /// <summary>Trimmed, lower case, only things that can be a host name, each once.</summary>
    public static List<string> Clean(IEnumerable<string?>? hosts) =>
        (hosts ?? Array.Empty<string>())
            .Select(HostRules.Normalize)
            .Where(IsValid)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Take(MaxEntries)
            .ToList();

    private static void Add(List<string> list, string host)
    {
        if (IsValid(host) && !list.Contains(host)) list.Add(host);
    }

    private static bool IsValid(string host) =>
        host.Length is > 0 and <= 253 && host.Contains('.') && Uri.CheckHostName(host) != UriHostNameType.Unknown;
}

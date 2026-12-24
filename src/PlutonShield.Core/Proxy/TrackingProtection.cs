namespace PlutonShield.Core.Proxy;

/// <summary>
/// The two privacy options that change what a browser sends to, and gets from, other sites. Whether a request goes to
/// another site is taken from the browser's own <c>Sec-Fetch-Site</c> header (it knows which names belong together, as
/// in "shop.co.uk"). A request without it (most programs that are not browsers, and plain http) is left as it is.
/// </summary>
public static class TrackingProtection
{
    /// <param name="header">Returns the value of a request header, or null when it is absent.</param>
    public static bool IsCrossSite(Func<string, string?> header) =>
        string.Equals(header("Sec-Fetch-Site")?.Trim(), "cross-site", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether cookies are kept away from a request and its answer. Opening a page is never one of them, even from a
    /// link on another site: the cookies of the page in the address bar are its own.
    /// </summary>
    public static bool IsThirdParty(string type, Func<string, string?> header) => type != "document" && IsCrossSite(header);

    /// <summary>
    /// The referrer to send instead: only the site, without the path and the query. Null when there is nothing to change.
    /// </summary>
    public static string? TrimmedReferrer(Func<string, string?> header)
    {
        if (!IsCrossSite(header)) return null;
        if (!Uri.TryCreate(header("Referer"), UriKind.Absolute, out var from) || from.Scheme is not ("http" or "https")) return null;

        var trimmed = from.GetLeftPart(UriPartial.Authority) + "/";
        // GetLeftPart keeps a "user:password@" in front of the host; that must not go along either.
        if (from.UserInfo.Length > 0) trimmed = trimmed.Replace(from.UserInfo + "@", "", StringComparison.Ordinal);
        return string.Equals(trimmed, header("Referer"), StringComparison.Ordinal) ? null : trimmed;
    }
}

using System.Runtime.InteropServices;
using System.Text;
using PlutonShield.Core.Logging;
using PlutonShield.Core.Network;
using PlutonShield.Core.Security;

namespace PlutonShield.Core.Runtime;

/// <summary>
/// A plain-text report the user can copy when something does not work. It holds no secrets: no certificate password,
/// no text of the user's own rules and no list of excluded sites (only how many there are).
/// </summary>
public static class Diagnostics
{
    public static string Report(ShieldRuntime rt, int logLines = 40)
    {
        var sb = new StringBuilder();
        void Line(string label, string? value) => sb.Append(label.PadRight(14)).Append(": ").AppendLine(value ?? "-");

        sb.AppendLine("Pluton Shield diagnostics");
        sb.AppendLine("======================");
        Line("Time", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
        Line("App", PlutonShield.Core.Update.AppVersion.Current.ToString());
        Line("System", $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture}), {RuntimeInformation.FrameworkDescription}");
        Line("Language", rt.Settings.Current.EffectiveLanguage + (string.IsNullOrEmpty(rt.Settings.Current.Language) ? " (automatic)" : ""));
        Line("Data folder", rt.Paths.Root);
        Line("Started with", string.Join(' ', Environment.GetCommandLineArgs().Skip(1)).Trim() is { Length: > 0 } a ? a : "(no arguments)");
        Line("Filter mode", rt.Settings.Current.FilterMode);
        var listsOff = SelfTest.DisabledNow(rt);
        Line("Lists off", listsOff.Count == 0 ? "none" : string.Join(", ", listsOff));
        Line("Autostart", (rt.Settings.Current.StartWithWindows ? "on" : "off") + "; " + StartupRegistration.Describe());

        sb.AppendLine().AppendLine("Protection");
        Line("State", rt.State.ToString() + (rt.Error is null ? "" : " - " + rt.Error));
        Line("Proxy", rt.Proxy.State + (rt.Proxy.State == Proxy.ProxyState.Running ? $" on 127.0.0.1:{rt.Proxy.Port}" : "") + (rt.Proxy.LastError is null ? "" : " - " + rt.Proxy.LastError));
        Line("Windows proxy", rt.SystemProxy.Disabled ? "left alone (--no-system-proxy)" : OperatingSystem.IsWindows() ? (rt.SystemProxy.IsOurs() ? "set to Pluton Shield" : "not Pluton Shield's") : "n/a");

        sb.AppendLine().AppendLine("Filters");
        var best = rt.Filters.BestDir;
        Line("Release", best is null ? "none" : rt.Filters.ReadManifest(best)?.Version + "  (" + best + ")");
        Line("Engine", rt.Engine.Current is null ? "not loaded" : $"loaded {rt.Engine.LoadedVersion}, {(rt.Engine.LoadedFromCache ? "from cache" : "from lists")}, {rt.Engine.LastLoadTime.TotalSeconds:F1}s");
        var custom = rt.Settings.Current.CustomFilters;
        Line("Custom rules", string.IsNullOrWhiteSpace(custom) ? "none" : custom.Split('\n').Count(l => l.Trim().Length > 0 && !l.TrimStart().StartsWith('!')) + " lines");
        Line("Last update", rt.LastUpdateCheck?.ToString("yyyy-MM-dd HH:mm:ss") ?? "not checked in this run");
        Line("Adult filter", rt.Settings.Current.AdultFilter ? rt.Adult.Describe() : "off");

        sb.AppendLine().AppendLine("Certificate");
        try
        {
            var c = rt.Certificate.GetStatus();
            Line("Created", c.Exists ? "yes" : "no");
            Line("Trusted", c.Exists ? (c.Trusted ? "yes" : "NO") : "-");
            Line("Thumbprint", c.Thumbprint);
            Line("Expires", c.Expires?.ToString("yyyy-MM-dd"));
            var firefox = FirefoxTrust.Profiles();
            Line("Firefox profiles", $"{firefox.Count}, Windows certificates turned off in {FirefoxTrust.TurnedOff(firefox).Count}");
        }
        catch (Exception ex)
        {
            Line("Error", ex.Message);
        }

        var s = rt.Settings.Current;
        sb.AppendLine().AppendLine("Settings");
        Line("Port", s.Port.ToString());
        var dns = SystemDns.Read();
        Line("DNS for the computer", dns.Provider is null ? "not changed" : dns.Provider.Name + (dns.InEffect ? "" : " (set, but another DNS server is in use)"));
        Line("HTTPS", s.FilterHttps ? "filtered" : "not filtered");
        Line("Element hiding", s.CosmeticFiltering ? "on" : "off");
        Line("Pop-ups", s.BlockPopups ? "blocked" : "allowed");
        Line("Referrer to other sites", s.TrimReferrer ? "trimmed" : "as sent");
        Line("Third-party cookies", s.BlockThirdPartyCookies ? "blocked" : "as sent");
        Line("SafeSearch", s.AdultFilter ? (s.ForceSafeSearch ? "kept on" : "left alone") : "n/a (adult filter is off)");
        Line("Auto update", s.AutoUpdate ? $"every {s.UpdateIntervalHours} h" : "off");
        Line("App updates", s.AutoAppUpdate ? "checked automatically" : "manual only");
        Line("Excluded sites", s.ExcludedHosts.Count.ToString());
        Line("Allowed domains / sites", $"{s.AllowedHosts.Count} / {s.AllowedSites.Count}");
        Line("Programs left alone", s.SkippedApps.Count.ToString());

        var st = rt.Stats.Snapshot();
        sb.AppendLine().AppendLine("This run");
        Line("Requests", st.Requests.ToString());
        Line("Blocked", $"{st.Blocked} (pop-ups {st.PopupsBlocked}, replaced {st.Redirected}, parameters removed {st.Rewritten})");
        Line("Pages cleaned", st.PagesCleaned.ToString());

        sb.AppendLine().AppendLine($"Last {logLines} log lines");
        foreach (var l in Log.Tail(logLines)) sb.AppendLine(l);
        return sb.ToString();
    }
}

using System.Text.RegularExpressions;
using PlutonShield.Core.Logging;

namespace PlutonShield.Core.Security;

/// <summary>
/// Firefox (120 and later) also trusts the root certificates added to Windows, the current user's included, so it accepts
/// the PlutonShield certificate with nothing to do. The exception is a profile where that was turned off
/// (<see cref="Preference"/> = false). This finds such profiles and, when the user asks, turns it back on with one line in
/// the profile's user.js, which Firefox reads each time it starts. The line is marked, so it can be taken out again.
/// </summary>
public static class FirefoxTrust
{
    public const string Preference = "security.enterprise_roots.enabled";

    private const string Marker = "// added by Pluton Shield";
    private static readonly string Line = $"user_pref(\"{Preference}\", true); {Marker}";

    private static readonly Regex Setting = new(
        @"^[ \t]*user_pref\(\s*[""']" + Regex.Escape(Preference) + @"[""']\s*,\s*(true|false)\s*\)\s*;",
        RegexOptions.Multiline | RegexOptions.CultureInvariant);

    private static readonly Regex OurLine = new(
        "^" + Regex.Escape(Line) + @"[ \t]*\r?(\n|\z)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>The Firefox profiles of this Windows user.</summary>
    public static IReadOnlyList<string> Profiles() => Profiles(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

    /// <summary>Profiles of the normal Firefox and of the Microsoft Store one. A folder counts once it has a prefs.js.</summary>
    public static IReadOnlyList<string> Profiles(string roamingAppData, string localAppData)
    {
        var profiles = new List<string>();
        try
        {
            var roots = new List<string>();
            if (roamingAppData.Length > 0) roots.Add(Path.Combine(roamingAppData, "Mozilla", "Firefox", "Profiles"));

            var packages = Path.Combine(localAppData, "Packages");
            if (localAppData.Length > 0 && Directory.Exists(packages))
            {
                roots.AddRange(Directory.GetDirectories(packages, "Mozilla.Firefox*")
                    .Select(p => Path.Combine(p, "LocalCache", "Roaming", "Mozilla", "Firefox", "Profiles")));
            }

            foreach (var root in roots.Where(Directory.Exists))
            {
                profiles.AddRange(Directory.GetDirectories(root).Where(d => File.Exists(Path.Combine(d, "prefs.js"))));
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"could not look for Firefox profiles: {ex.Message}");
        }

        return profiles;
    }

    /// <summary>The value a prefs.js or user.js gives the preference; the last line wins. Null when it says nothing.</summary>
    public static bool? ReadSetting(string content)
    {
        var last = Setting.Matches(content).LastOrDefault();
        return last is null ? null : last.Groups[1].Value == "true";
    }

    /// <summary>The profiles that will not trust certificates added to Windows the next time Firefox starts.</summary>
    public static IReadOnlyList<string> TurnedOff(IEnumerable<string> profiles) => profiles.Where(IsTurnedOff).ToList();

    private static bool IsTurnedOff(string profile)
    {
        try
        {
            // user.js is applied over prefs.js at every start. No line in either means the default, which is on.
            var value = ReadSetting(Read(Path.Combine(profile, "user.js")))
                        ?? ReadSetting(Read(Path.Combine(profile, "prefs.js")));
            return value == false;
        }
        catch (Exception ex)
        {
            Log.Warn($"could not read a Firefox profile: {ex.Message}");
            return false;
        }
    }

    /// <summary>A user.js with our line at the end, where it wins. The other lines stay as they are.</summary>
    public static string AddLine(string userJs)
    {
        var newline = userJs.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var kept = RemoveLine(userJs);
        if (kept.Length > 0 && !kept.EndsWith('\n')) kept += newline;
        return kept + Line + newline;
    }

    public static string RemoveLine(string userJs) => OurLine.Replace(userJs, "");

    /// <returns>How many profiles were changed.</returns>
    public static int TurnOn(IEnumerable<string> profiles) => Rewrite(profiles, AddLine);

    /// <summary>Takes our line out again: when the certificate is removed, and at uninstall.</summary>
    /// <returns>How many profiles were changed.</returns>
    public static int Undo(IEnumerable<string> profiles) => Rewrite(profiles, RemoveLine);

    private static int Rewrite(IEnumerable<string> profiles, Func<string, string> change)
    {
        var changed = 0;
        foreach (var profile in profiles)
        {
            try
            {
                var path = Path.Combine(profile, "user.js");
                var before = Read(path);
                var after = change(before);
                if (after == before) continue;

                if (after.Trim().Length == 0)
                {
                    File.Delete(path);
                }
                else
                {
                    // Written beside and moved over, so a failure cannot leave the user's user.js cut short.
                    var temp = path + ".plutonshield";
                    File.WriteAllText(temp, after);
                    File.Move(temp, path, overwrite: true);
                }

                changed++;
            }
            catch (Exception ex)
            {
                Log.Warn($"could not change a Firefox profile: {ex.Message}");
            }
        }

        return changed;
    }

    private static string Read(string path) => File.Exists(path) ? File.ReadAllText(path) : "";
}

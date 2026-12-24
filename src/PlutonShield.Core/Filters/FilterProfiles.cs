using PlutonShield.Core.Settings;

namespace PlutonShield.Core.Filters;

/// <summary>Which filter lists are used.</summary>
public enum FilterMode
{
    /// <summary>The recommended set (<see cref="FilterProfiles.StandardLists"/> plus the app's own system lists).</summary>
    Standard,
    /// <summary>Every list of the release, including lists that a later release adds.</summary>
    Aggressive,
    /// <summary>The user's own choice (<see cref="AppSettings.DisabledLists"/>).</summary>
    Custom,
}

/// <summary>
/// Turns the mode in the settings into the lists to leave out. The user's own choice is only written while the mode is
/// <see cref="FilterMode.Custom"/>, so it is still there after a visit to Standard or Aggressive.
/// </summary>
public static class FilterProfiles
{
    /// <summary>
    /// The lists of the Standard mode, by file name. The pop-up and whole-page lists are on as well, by their role.
    /// A list that a later release adds is not part of Standard until it is named here.
    /// </summary>
    public static readonly IReadOnlySet<string> StandardLists = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        // ads
        "easylist.txt", "ublock-filters.txt", "vie-1.txt",
        // privacy
        "easyprivacy.txt", "ublock-privacy.txt", "plowe-0.txt",
        // security
        "ublock-badware.txt", "urlhaus-1.txt", "ubo-resource-abuse.txt",
        // fixes
        "ublock-unbreak.txt", "ublock-quick-fixes.txt",
    };

    public static FilterMode ModeOf(AppSettings settings) => settings.FilterMode switch
    {
        "standard" => FilterMode.Standard,
        "aggressive" => FilterMode.Aggressive,
        "custom" => FilterMode.Custom,
        // Settings from before there were modes: a user who had turned lists off keeps that choice.
        _ => settings.DisabledLists.Count > 0 ? FilterMode.Custom : FilterMode.Standard,
    };

    /// <summary>The value of <see cref="AppSettings.FilterMode"/> for a mode.</summary>
    public static string NameOf(FilterMode mode) => mode.ToString().ToLowerInvariant();

    /// <summary>The names of the lists to leave out of <paramref name="manifest"/> (the release in use).</summary>
    public static IReadOnlyCollection<string> DisabledFor(AppSettings settings, FilterManifest? manifest) =>
        ModeOf(settings) switch
        {
            FilterMode.Aggressive => Array.Empty<string>(),
            FilterMode.Custom => settings.DisabledLists,
            _ => manifest is null ? Array.Empty<string>() : OutsideStandard(manifest),
        };

    /// <summary>
    /// The user picked a mode. The first time Custom is picked there is no choice to go back to, so it starts from the
    /// lists that are on now: picking it does not change what is blocked.
    /// </summary>
    public static void Select(AppSettings settings, FilterMode mode, FilterManifest? manifest)
    {
        if (mode == FilterMode.Custom && !settings.HasCustomLists)
        {
            // Without a release the lists that are on are not known: nothing to start from.
            if (manifest is null) return;
            settings.DisabledLists = DisabledFor(settings, manifest).ToList();
            settings.HasCustomLists = true;
        }

        settings.FilterMode = NameOf(mode);
    }

    /// <summary>
    /// The user switched lists on or off by hand. When that changes anything, the lists that are on now become the
    /// Custom choice and the mode becomes Custom.
    /// </summary>
    public static void SetLists(AppSettings settings, FilterManifest manifest, IEnumerable<string> names, bool on)
    {
        var off = new HashSet<string>(DisabledFor(settings, manifest), StringComparer.OrdinalIgnoreCase);
        var changed = false;
        foreach (var name in names)
        {
            changed |= on ? off.Remove(name) : off.Add(name);
        }

        if (!changed) return;

        settings.DisabledLists = off.Order(StringComparer.OrdinalIgnoreCase).ToList();
        settings.HasCustomLists = true;
        settings.FilterMode = NameOf(FilterMode.Custom);
    }

    private static IReadOnlyCollection<string> OutsideStandard(FilterManifest manifest)
    {
        var lists = manifest.Files.Where(f => f.Kind == "list").ToList();

        // Filters from another address may use other names altogether: then there is no Standard set to pick, and
        // turning nearly everything off would be worse than leaving all of it on.
        if (!lists.Any(f => StandardLists.Contains(f.Name))) return Array.Empty<string>();

        return lists
            .Where(f => f.Role is not ("popup" or "document") && !StandardLists.Contains(f.Name))
            .Select(f => f.Name)
            .ToList();
    }
}

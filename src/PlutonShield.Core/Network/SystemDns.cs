using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.Versioning;
using PlutonShield.Core.Logging;

namespace PlutonShield.Core.Network;

public sealed record DnsProvider(string Id, string Name, IReadOnlyList<string> Addresses, string DohTemplate);

/// <summary>The filtering DNS services that can be chosen for the whole computer.</summary>
public static class DnsProviders
{
    /// <summary>Blocks malware and phishing domains; no ads or trackers.</summary>
    public static readonly DnsProvider Quad9 = new("quad9", "Quad9",
        ["9.9.9.9", "149.112.112.112", "2620:fe::fe", "2620:fe::9"], "https://dns.quad9.net/dns-query");

    /// <summary>The default AdGuard DNS server: blocks ads, trackers, malware and phishing domains.</summary>
    public static readonly DnsProvider AdGuard = new("adguard", "AdGuard DNS",
        ["94.140.14.14", "94.140.15.15", "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff"], "https://dns.adguard-dns.com/dns-query");

    public static IReadOnlyList<DnsProvider> All { get; } = [Quad9, AdGuard];

    public static DnsProvider? Find(string? id) => All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
}

/// <param name="Provider">What PlutonShield set, or null when the DNS setting is the user's own.</param>
/// <param name="InEffect">The network in use really asks that provider (false for example under a VPN with its own DNS).</param>
public sealed record DnsStatus(DnsProvider? Provider, bool InEffect);

public enum DnsResult
{
    Done,

    /// <summary>The user said no to the Windows administrator prompt.</summary>
    Declined,
    NoAdapter,
    Failed,
}

/// <summary>
/// DNS filtering for the whole computer: points Windows at a filtering DNS service and back. Unlike the proxy this is a
/// machine-wide setting that needs administrator rights, so the program starts a second, elevated copy of itself for the
/// change (Windows asks first). The setting stays while PlutonShield is closed, until it is turned off or uninstalled.
/// </summary>
public static class SystemDns
{
    private const int ExitNoAdapter = 3;
    private const int ErrorCancelled = 1223;

    public static DnsStatus Read()
    {
        if (!OperatingSystem.IsWindows()) return new DnsStatus(null, false);
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(DnsScripts.StateKey);
            var provider = DnsProviders.Find(key?.GetValue("Provider") as string);
            return new DnsStatus(provider, provider is not null && InEffect(provider, ActiveServers()));
        }
        catch (Exception ex)
        {
            Log.Warn($"could not read the DNS setting: {ex.Message}");
            return new DnsStatus(null, false);
        }
    }

    /// <summary>True when there is something to put back (also after a change that stopped half way).</summary>
    public static bool HasSavedSettings()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(DnsScripts.StateKey);
            return key is not null;
        }
        catch (Exception ex)
        {
            Log.Warn($"could not read the DNS setting: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Every active adapter asks the provider and no other IPv4 server. Only IPv4 is checked for strangers: without an
    /// IPv6 server Windows lists placeholder addresses there.
    /// </summary>
    public static bool InEffect(DnsProvider provider, IReadOnlyCollection<IReadOnlyList<IPAddress>> serversPerAdapter)
    {
        var ours = provider.Addresses.Select(IPAddress.Parse).ToHashSet();
        return serversPerAdapter.Count > 0 && serversPerAdapter.All(servers =>
            servers.Any(ours.Contains)
            && servers.Where(a => a.AddressFamily == AddressFamily.InterNetwork).All(ours.Contains));
    }

    // Adapters that lead somewhere (they have a gateway): virtual switches without one do not look names up.
    private static List<IReadOnlyList<IPAddress>> ActiveServers() =>
        NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                        && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel))
            .Select(n => n.GetIPProperties())
            .Where(p => p.GatewayAddresses.Count > 0)
            .Select(p => (IReadOnlyList<IPAddress>)p.DnsAddresses.ToList())
            .ToList();

    /// <summary>
    /// Sets <paramref name="provider"/> (null puts the earlier settings back). Blocks until it is done: call it off the UI
    /// thread. <paramref name="selfArguments"/> are the arguments with which this program, started again with
    /// administrator rights, ends up in <see cref="RunElevated"/>.
    /// </summary>
    public static DnsResult Change(DnsProvider? provider, string selfArguments)
    {
        if (!OperatingSystem.IsWindows()) return DnsResult.Failed;
        if (Environment.IsPrivilegedProcess) return ToResult(RunElevated(provider?.Id ?? "off"));

        try
        {
            var start = new ProcessStartInfo(Environment.ProcessPath!, selfArguments)
            {
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            using var process = Process.Start(start) ?? throw new InvalidOperationException("no process was started");
            process.WaitForExit();
            return ToResult(process.ExitCode);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return DnsResult.Declined;
        }
        catch (Exception ex)
        {
            Log.Error($"could not change the DNS setting: {ex.Message}");
            return DnsResult.Failed;
        }
    }

    private static DnsResult ToResult(int exitCode) => exitCode switch
    {
        0 => DnsResult.Done,
        ExitNoAdapter => DnsResult.NoAdapter,
        _ => DnsResult.Failed,
    };

    /// <summary>The work of the elevated copy. <paramref name="id"/> is a provider's id or "off".</summary>
    /// <returns>The exit code for the process.</returns>
    public static int RunElevated(string? id)
    {
        if (!OperatingSystem.IsWindows() || !Environment.IsPrivilegedProcess) return 1;
        var provider = DnsProviders.Find(id);
        if (provider is null && !string.Equals(id, "off", StringComparison.OrdinalIgnoreCase)) return 2;

        try
        {
            return RunPowerShell(DnsScripts.For(provider));
        }
        catch (Exception ex)
        {
            Log.Error($"could not change the DNS setting: {ex.Message}");
            return 1;
        }
    }

    [SupportedOSPlatform("windows")]
    private static int RunPowerShell(string script)
    {
        // The full path, so that nothing else called powershell.exe can be started with these rights.
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
        };
        foreach (var argument in (string[])["-NoProfile", "-NonInteractive", "-Command", script]) start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell did not start");
        var errors = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) Log.Error($"DNS change failed ({process.ExitCode}): {errors.Trim()}");
        return process.ExitCode;
    }
}

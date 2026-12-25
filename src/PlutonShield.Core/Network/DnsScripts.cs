namespace PlutonShield.Core.Network;

/// <summary>
/// The Windows PowerShell that changes the DNS servers. It runs elevated, so nothing in it comes from the user or from a
/// file: only the constants of <see cref="DnsProviders"/> are put into it. What was there before is kept in the machine's
/// registry (only an administrator can write it), so restoring cannot be steered by a program without those rights.
/// </summary>
public static class DnsScripts
{
    /// <summary>Under HKEY_LOCAL_MACHINE. Exists only while PlutonShield's DNS servers are set.</summary>
    public const string StateKey = @"SOFTWARE\PlutonShield\Dns";

    private const string Common = """
        $ErrorActionPreference = 'Stop'
        # Elevated: load only the modules that come with Windows, never ones from the user's Documents folder.
        $env:PSModulePath = $PSHOME + '\Modules'
        $root = 'HKLM:\__STATE__'
        $ours = @(__OURS__)
        $tcpip = 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\'
        $tcpip6 = 'HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\'

        # The DNS servers typed in by hand for an adapter; empty when it takes them from the network.
        function Read-StaticDns($key) {
            return [string](Get-ItemProperty -Path $key -Name NameServer -ErrorAction SilentlyContinue).NameServer
        }

        function Split-List($text) {
            return @(([string]$text) -split '[ ,;]+' | Where-Object { $_ })
        }

        function Restore-Dns {
            if (-not (Test-Path $root)) { return }
            if (Test-Path ($root + '\Adapters')) {
                $adapters = @(Get-NetAdapter -ErrorAction SilentlyContinue)
                foreach ($entry in @(Get-ChildItem ($root + '\Adapters'))) {
                    $guid = $entry.PSChildName
                    $now = @(Split-List (Read-StaticDns ($tcpip + $guid))) + @(Split-List (Read-StaticDns ($tcpip6 + $guid)))
                    # Changed by hand since: that choice stays.
                    if (@($now | Where-Object { $ours -contains $_ }).Count -eq 0) { continue }

                    $saved = Get-ItemProperty -Path ($root + '\Adapters\' + $guid)
                    $adapter = $adapters | Where-Object { $_.InterfaceGuid -eq $guid } | Select-Object -First 1
                    if ($adapter) {
                        $before = @(Split-List $saved.V4) + @(Split-List $saved.V6)
                        Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ResetServerAddresses
                        if ($before.Count -gt 0) { Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $before }
                    }
                    else {
                        # Unplugged (a USB adapter): write its settings directly, for when it comes back.
                        if (Test-Path ($tcpip + $guid)) { Set-ItemProperty -Path ($tcpip + $guid) -Name NameServer -Value ([string]$saved.V4) }
                        if (Test-Path ($tcpip6 + $guid)) { Set-ItemProperty -Path ($tcpip6 + $guid) -Name NameServer -Value ([string]$saved.V6) }
                    }
                }
            }
            if (Test-Path ($root + '\Doh')) {
                foreach ($entry in @(Get-ChildItem ($root + '\Doh'))) {
                    $doh = Get-ItemProperty -Path ($root + '\Doh\' + $entry.PSChildName)
                    if ($doh.Added -eq 1) {
                        Remove-DnsClientDohServerAddress -ServerAddress $doh.Address -ErrorAction SilentlyContinue
                    }
                    else {
                        Set-DnsClientDohServerAddress -ServerAddress $doh.Address -AutoUpgrade ($doh.AutoUpgrade -eq 1) -AllowFallbackToUdp ($doh.Fallback -eq 1) -ErrorAction SilentlyContinue
                    }
                }
            }
            Remove-Item -Path $root -Recurse -Force
        }

        """;

    private const string Off = """
        Restore-Dns
        Clear-DnsClientCache
        exit 0
        """;

    private const string On = """
        # Start from the user's own settings, also when switching from one provider to the other.
        Restore-Dns
        $servers = @(__SERVERS__)
        $adapters = @(Get-NetAdapter -Physical | Where-Object { $_.Status -ne 'Disabled' -and $_.Status -ne 'Not Present' })
        if ($adapters.Count -eq 0) { exit 3 }
        try {
            foreach ($adapter in $adapters) {
                $guid = $adapter.InterfaceGuid
                $key = $root + '\Adapters\' + $guid
                New-Item -Path $key -Force | Out-Null
                New-ItemProperty -Path $key -Name V4 -Value (Read-StaticDns ($tcpip + $guid)) -Force | Out-Null
                New-ItemProperty -Path $key -Name V6 -Value (Read-StaticDns ($tcpip6 + $guid)) -Force | Out-Null
            }

            # Encrypted DNS (DNS over HTTPS) where Windows can do it: Windows 11. It may fall back to plain DNS.
            if (Get-Command Add-DnsClientDohServerAddress -ErrorAction SilentlyContinue) {
                foreach ($address in $servers) {
                    $known = Get-DnsClientDohServerAddress -ServerAddress $address -ErrorAction SilentlyContinue
                    $key = $root + '\Doh\' + $address.Replace(':', '-')
                    New-Item -Path $key -Force | Out-Null
                    New-ItemProperty -Path $key -Name Address -Value $address -Force | Out-Null
                    if ($known) {
                        New-ItemProperty -Path $key -Name Added -Value 0 -PropertyType DWord -Force | Out-Null
                        New-ItemProperty -Path $key -Name AutoUpgrade -Value ([int][bool]$known.AutoUpgrade) -PropertyType DWord -Force | Out-Null
                        New-ItemProperty -Path $key -Name Fallback -Value ([int][bool]$known.AllowFallbackToUdp) -PropertyType DWord -Force | Out-Null
                        Set-DnsClientDohServerAddress -ServerAddress $address -AutoUpgrade $true -AllowFallbackToUdp $true
                    }
                    else {
                        New-ItemProperty -Path $key -Name Added -Value 1 -PropertyType DWord -Force | Out-Null
                        Add-DnsClientDohServerAddress -ServerAddress $address -DohTemplate '__DOH__' -AutoUpgrade $true -AllowFallbackToUdp $true
                    }
                }
            }

            foreach ($adapter in $adapters) {
                try { Set-DnsClientServerAddress -InterfaceIndex $adapter.ifIndex -ServerAddresses $servers }
                catch { if ($adapter.Status -eq 'Up') { throw } }
            }
            New-ItemProperty -Path $root -Name Provider -Value '__ID__' -Force | Out-Null
        }
        catch {
            [Console]::Error.WriteLine($_.Exception.Message)
            Restore-Dns
            exit 1
        }
        Clear-DnsClientCache
        exit 0
        """;

    /// <summary>The script that sets <paramref name="provider"/>, or puts the earlier settings back when it is null.</summary>
    public static string For(DnsProvider? provider)
    {
        var script = Common.Replace("__STATE__", StateKey, StringComparison.Ordinal)
            .Replace("__OURS__", Quoted(DnsProviders.All.SelectMany(p => p.Addresses)), StringComparison.Ordinal);
        if (provider is null) return script + Off;

        return script + On.Replace("__SERVERS__", Quoted(provider.Addresses), StringComparison.Ordinal)
            .Replace("__DOH__", provider.DohTemplate, StringComparison.Ordinal)
            .Replace("__ID__", provider.Id, StringComparison.Ordinal);
    }

    private static string Quoted(IEnumerable<string> values) => string.Join(", ", values.Select(v => $"'{v}'"));
}

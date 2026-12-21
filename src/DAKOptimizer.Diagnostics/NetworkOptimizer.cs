using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed class NetworkOptimizer
{
    private readonly IWindowsCommandRunner _runner;
    private readonly ChangeJournal? _journal;
    public NetworkOptimizer(IWindowsCommandRunner? runner = null, ChangeJournal? journal = null) { _runner = runner ?? new ProcessCommandRunner(); _journal = journal; }

    public IReadOnlyList<NetworkAdapterInfo> Adapters() => NetworkInterface.GetAllNetworkInterfaces()
        .Select(x => new NetworkAdapterInfo(x.Name, x.Description, x.OperationalStatus == OperationalStatus.Up,
            x.NetworkInterfaceType.ToString(), x.GetIPProperties().UnicastAddresses.Select(a => a.Address.ToString()).ToArray(), x.Speed))
        .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    public IReadOnlyList<DnsServerInfo> DnsServers()
    {
        if (!OperatingSystem.IsWindows() && _runner is ProcessCommandRunner) return Array.Empty<DnsServerInfo>();
        var result = _runner.Run("ipconfig.exe", "/all");
        if (result.ExitCode != 0) return Array.Empty<DnsServerInfo>();
        var rows = new List<DnsServerInfo>(); string? adapter = null; var servers = new List<string>();
        void Flush() { if (adapter is not null && servers.Count > 0) rows.Add(new(adapter, servers.ToArray())); servers.Clear(); }
        foreach (var raw in result.StandardOutput.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (!char.IsWhiteSpace(line.FirstOrDefault()) && line.Contains(':')) { Flush(); adapter = line.Trim().TrimEnd(':'); continue; }
            var match = Regex.Match(line, @"(?:DNS Servers|Servidores DNS)\s*\.?:\s*(?<ip>[0-9a-fA-F:.]+)");
            if (match.Success && IPAddress.TryParse(match.Groups["ip"].Value, out _)) servers.Add(match.Groups["ip"].Value);
        }
        Flush(); return rows;
    }

    public IReadOnlyList<NetworkConnectivityResult> CheckConnectivity(IEnumerable<string> hosts, int timeoutMs = 3000)
    {
        var results = new List<NetworkConnectivityResult>();
        foreach (var host in hosts.Where(x => !string.IsNullOrWhiteSpace(x)).Take(10))
        {
            using var ping = new Ping();
            try { var reply = ping.Send(host.Trim(), Math.Clamp(timeoutMs, 250, 10000)); results.Add(new(host.Trim(), reply.Status == IPStatus.Success, reply.Status == IPStatus.Success ? reply.RoundtripTime : null, reply.Status.ToString())); }
            catch (Exception ex) { results.Add(new(host.Trim(), false, null, ex.Message)); }
        }
        return results;
    }

    public NetworkOptimizationReport Diagnose(IEnumerable<string>? hosts = null) =>
        new(Adapters(), DnsServers(), CheckConnectivity(hosts ?? new[] { "1.1.1.1", "8.8.8.8" }), DateTimeOffset.UtcNow);

    public bool SetDnsServers(string adapterName, IReadOnlyList<string> servers, bool explicitConfirmation)
    {
        if (!explicitConfirmation || string.IsNullOrWhiteSpace(adapterName) || servers.Count is < 1 or > 3 || servers.Any(x => !IPAddress.TryParse(x, out _))) return false;
        var escaped = adapterName.Replace("'", "''", StringComparison.Ordinal);
        var command = $"Set-DnsClientServerAddress -InterfaceAlias '{escaped}' -ServerAddresses ({string.Join(",", servers.Select(x => $"'{x}'"))})";
        var succeeded = _runner.Run("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"").ExitCode == 0;
        if (succeeded) _journal?.Record(new ChangeRecord(Guid.NewGuid().ToString("N"), "Network", $"DNS do adaptador {adapterName}", "não capturado", string.Join(",", servers), false, DateTimeOffset.UtcNow));
        return succeeded;
    }

    public bool FlushDns(bool explicitConfirmation) => explicitConfirmation && _runner.Run("ipconfig.exe", "/flushdns").ExitCode == 0;
}

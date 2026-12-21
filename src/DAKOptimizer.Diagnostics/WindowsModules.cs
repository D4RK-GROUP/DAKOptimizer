using System.Diagnostics;
using System.Net.NetworkInformation;
using System.ServiceProcess;
using System.Text.Json;
using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed record NetworkProbe(string Host,bool Reachable,long? RoundtripMs,string Error);
public sealed record CommandResult(int ExitCode, string StandardOutput, string StandardError);
public interface IWindowsCommandRunner { CommandResult Run(string fileName, string arguments); }

public sealed class ProcessCommandRunner : IWindowsCommandRunner
{
    public CommandResult Run(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo(fileName, arguments) { UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true, CreateNoWindow=true };
        using var process = Process.Start(psi) ?? throw new InvalidOperationException("Não foi possível iniciar o comando.");
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit(15000);
        return new(process.ExitCode, output, error);
    }
}

public sealed class AppxManager
{
    private readonly IWindowsCommandRunner _runner;
    private static readonly HashSet<string> EssentialNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft.WindowsStore", "Microsoft.StorePurchaseApp", "Microsoft.Windows.ShellExperienceHost",
        "Microsoft.Windows.StartMenuExperienceHost", "Microsoft.Windows.Search", "Microsoft.Windows.CBSPreview"
    };

    public AppxManager(IWindowsCommandRunner? runner = null) => _runner = runner ?? new ProcessCommandRunner();

    public IReadOnlyList<AppxPackage> Inventory()
    {
        if (!OperatingSystem.IsWindows() && _runner is ProcessCommandRunner) return Array.Empty<AppxPackage>();
        var result = _runner.Run("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-AppxPackage | Select-Object Name,PackageFullName,Publisher,Version | ConvertTo-Json -Compress\"");
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.StandardOutput)) return Array.Empty<AppxPackage>();
        try
        {
            var json = result.StandardOutput.Trim();
            if (json.StartsWith("[")) return JsonSerializer.Deserialize<List<AppxPackage>>(json) ?? new();
            var one = JsonSerializer.Deserialize<AppxPackage>(json);
            return one is null ? Array.Empty<AppxPackage>() : new[] { one };
        }
        catch (JsonException) { return Array.Empty<AppxPackage>(); }
    }

    public IReadOnlyList<AppxPackageAssessment> Assess(IReadOnlyList<AppxPackage>? packages = null) =>
        (packages ?? Inventory()).Select(p => new AppxPackageAssessment(p, IsEssential(p), EssentialReason(p))).ToArray();

    public AppxRemovalResult Remove(string packageFullName, bool explicitConfirmation)
    {
        if (!OperatingSystem.IsWindows() && _runner is ProcessCommandRunner) return new(packageFullName, explicitConfirmation, false, "Remoção disponível somente no Windows.");
        if (string.IsNullOrWhiteSpace(packageFullName)) return new(packageFullName, explicitConfirmation, false, "PackageFullName inválido.");
        var package = Inventory().FirstOrDefault(p => string.Equals(p.FullName, packageFullName, StringComparison.OrdinalIgnoreCase));
        if (package is null) return new(packageFullName, explicitConfirmation, false, "Pacote não encontrado no inventário.");
        if (IsEssential(package)) return new(packageFullName, explicitConfirmation, false, "Pacote essencial protegido.");
        if (!explicitConfirmation) return new(packageFullName, false, false, "Confirmação explícita obrigatória.");
        var escaped = packageFullName.Replace("'", "''", StringComparison.Ordinal);
        var result = _runner.Run("powershell.exe", $"-NoProfile -NonInteractive -Command \"Remove-AppxPackage -Package '{escaped}' -ErrorAction Stop\"");
        return new(packageFullName, true, result.ExitCode == 0, result.ExitCode == 0 ? "Pacote removido." : result.StandardError.Trim());
    }

    private static bool IsEssential(AppxPackage package) => EssentialNames.Contains(package.Name) ||
        package.Name.StartsWith("Microsoft.Windows.", StringComparison.OrdinalIgnoreCase) &&
        (package.Name.Contains("ShellExperienceHost", StringComparison.OrdinalIgnoreCase) || package.Name.Contains("StartMenu", StringComparison.OrdinalIgnoreCase));
    private static string EssentialReason(AppxPackage package) => IsEssential(package) ? "Componente de shell/Store identificado como essencial; remoção bloqueada." : "Não classificado como essencial pelo catálogo documentado.";
}

public interface IServiceBackend
{
    ServiceSnapshot Read(string name);
    void Start(string name);
    void Stop(string name);
}

public sealed class ServiceControllerBackend : IServiceBackend
{
    public ServiceSnapshot Read(string name)
    {
        using var service = new ServiceController(name);
        service.Refresh();
        return new(name, service.Status.ToString(), "Unknown", DateTimeOffset.UtcNow);
    }
    public void Start(string name) { using var service = new ServiceController(name); service.Start(); service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20)); }
    public void Stop(string name) { using var service = new ServiceController(name); service.Stop(); service.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(20)); }
}

public sealed class ServiceManager
{
    private static readonly HashSet<string> ProtectedServices = new(StringComparer.OrdinalIgnoreCase)
    { "WinDefend", "MpsSvc", "wuauserv", "RpcSs", "DcomLaunch", "Dhcp", "Dnscache", "EventLog", "PlugPlay", "BFE" };
    private readonly IServiceBackend _backend;
    private readonly BackupStore? _backups;
    private readonly ChangeJournal? _journal;
    public ServiceManager(IServiceBackend? backend = null, BackupStore? backups = null, ChangeJournal? journal = null) { _backend = backend ?? new ServiceControllerBackend(); _backups = backups; _journal = journal; }
    public bool CanControl(string name) => !string.IsNullOrWhiteSpace(name) && !ProtectedServices.Contains(name);
    public ServiceSnapshot Capture(string name) => _backend.Read(name);
    public ServiceOperationResult SetRunning(string name, bool running)
    {
        if (!CanControl(name)) throw new InvalidOperationException("Serviço protegido ou nome inválido.");
        var before = Capture(name);
        if (string.Equals(before.Status, running ? "Running" : "Stopped", StringComparison.OrdinalIgnoreCase)) return new(before, before, false, "Estado já corresponde ao solicitado.");
        var backupPath = _backups?.Save($"service-{name}", before);
        if (running) _backend.Start(name); else _backend.Stop(name);
        var after = Capture(name);
        _journal?.Record(new ChangeRecord(Guid.NewGuid().ToString("N"), "Services", $"Estado do serviço {name}", before.Status, after.Status, true, DateTimeOffset.UtcNow, backupPath));
        return new(before, after, true, "Estado alterado e snapshot anterior preservado.");
    }
    public ServiceOperationResult Restore(ServiceSnapshot snapshot)
    {
        if (!CanControl(snapshot.Name)) throw new InvalidOperationException("Serviço protegido ou nome inválido.");
        var current = Capture(snapshot.Name);
        var targetRunning = string.Equals(snapshot.Status, "Running", StringComparison.OrdinalIgnoreCase);
        if (string.Equals(current.Status, snapshot.Status, StringComparison.OrdinalIgnoreCase)) return new(current, current, false, "Estado original já está presente.");
        if (targetRunning) _backend.Start(snapshot.Name); else _backend.Stop(snapshot.Name);
        var after = Capture(snapshot.Name);
        return new(current, after, true, "Estado anterior restaurado quando possível.");
    }
}

public sealed class WindowsModules
{
    private readonly ServiceManager _services;
    public WindowsModules(IServiceBackend? backend = null) => _services = new ServiceManager(backend);
    public bool CanControlService(string name) => _services.CanControl(name);
    public void StartService(string name) => _services.SetRunning(name, true);
    public void StopService(string name) => _services.SetRunning(name, false);
    public ServiceSnapshot CaptureService(string name) => _services.Capture(name);
    public ServiceOperationResult RestoreService(ServiceSnapshot snapshot) => _services.Restore(snapshot);
    public IReadOnlyList<NetworkProbe> ProbeHosts(IEnumerable<string> hosts)
    {
        var results = new List<NetworkProbe>();
        foreach (var host in hosts.Where(x => !string.IsNullOrWhiteSpace(x)).Take(10))
        {
            using var ping = new Ping();
            try { var reply = ping.Send(host, 3000); results.Add(new(host, reply.Status == IPStatus.Success, reply.RoundtripTime, reply.Status.ToString())); }
            catch (Exception ex) { results.Add(new(host, false, null, ex.Message)); }
        }
        return results;
    }
    public IReadOnlyList<AppxPackage> AppxPackages() => new AppxManager().Inventory();
}

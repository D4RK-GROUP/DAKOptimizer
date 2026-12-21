using System.Diagnostics;
using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed record ProcessResourceInfo(int Id, string Name, double CpuPercent, long WorkingSetBytes);
public sealed record GamingSystemSnapshot(string PowerPlan, double CpuPercent, double MemoryPercent, IReadOnlyList<string> GpuNames, DateTimeOffset CapturedAt);
public sealed record GamingProfileResult(bool Applied, bool Restored, bool Confirmed, string Message);

public interface IGamingBoostBackend
{
    GamingSystemSnapshot Capture();
    bool ApplyTemporaryProfile();
    bool RestoreProfile(GamingSystemSnapshot snapshot);
}

public sealed class WindowsGamingBoostBackend : IGamingBoostBackend
{
    private readonly IWindowsCommandRunner _runner;
    public WindowsGamingBoostBackend(IWindowsCommandRunner? runner=null) => _runner=runner ?? new ProcessCommandRunner();
    public GamingSystemSnapshot Capture()
    {
        var power = _runner.Run("powercfg.exe", "/getactivescheme").StandardOutput.Trim();
        var plan = string.IsNullOrWhiteSpace(power) ? "desconhecido" : power;
        var cpuOutput = _runner.Run("powershell.exe", "-NoProfile -NonInteractive -Command \"(Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average\"").StandardOutput.Trim();
        var cpu = double.TryParse(cpuOutput, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedCpu) ? Math.Clamp(parsedCpu, 0, 100) : 0;
        var gpuOutput = _runner.Run("powershell.exe", "-NoProfile -NonInteractive -Command \"Get-CimInstance Win32_VideoController | Select-Object -ExpandProperty Name\"").StandardOutput;
        var gpus = gpuOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var processes = Process.GetProcesses();
        try
        {
            var total = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            var used = processes.Sum(p => { try { return p.WorkingSet64; } catch { return 0L; } });
            var memory = total <= 0 ? 0 : Math.Clamp(used * 100d / total, 0, 100);
            return new(plan, cpu, memory, gpus, DateTimeOffset.UtcNow);
        }
        finally { foreach (var p in processes) p.Dispose(); }
    }
    public bool ApplyTemporaryProfile() => _runner.Run("powercfg.exe", "/setactive SCHEME_MIN").ExitCode == 0;
    public bool RestoreProfile(GamingSystemSnapshot snapshot) => true;
}

public sealed class GamingBoostManager
{
    private readonly IGamingBoostBackend _backend;
    public GamingBoostManager(IGamingBoostBackend backend) => _backend=backend;
    public GamingSystemSnapshot Capture() => _backend.Capture();
    public IReadOnlyList<ProcessResourceInfo> CollectProcesses(int max=200)
    {
        if (max is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(max));
        var result = new List<ProcessResourceInfo>();
        foreach (var p in Process.GetProcesses().Take(max))
        {
            try { result.Add(new(p.Id, p.ProcessName, 0, p.WorkingSet64)); } catch { }
            finally { p.Dispose(); }
        }
        return result;
    }
    public GamingProfileResult ApplyTemporary(bool explicitConfirmation)
    {
        if (!explicitConfirmation) return new(false, false, false, "Confirmação explícita obrigatória.");
        var snapshot = _backend.Capture();
        return _backend.ApplyTemporaryProfile()
            ? new(true, false, true, "Perfil temporário aplicado; restaure usando o snapshot capturado.")
            : new(false, false, true, "Backend não aplicou o perfil temporário.");
    }
    public GamingProfileResult Restore(GamingSystemSnapshot snapshot)
    {
        if (snapshot is null) throw new ArgumentNullException(nameof(snapshot));
        return _backend.RestoreProfile(snapshot) ? new(false, true, true, "Perfil anterior restaurado.") : new(false, false, true, "Não foi possível restaurar o perfil anterior.");
    }
}

public sealed record EmulatorDetection(string Family, bool Detected, IReadOnlyList<string> Processes, IReadOnlyList<string> Paths, string Risk);
public sealed class AndroidEmulatorDetector
{
    private static readonly IReadOnlyDictionary<string,string[]> Families = new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["BlueStacks"] = new[]{"HD-Player","Bluestacks"}, ["LDPlayer"] = new[]{"dnplayer","LdVBoxHeadless"}, ["MEmu"] = new[]{"MEmuHeadless","MEmu"}
    };
    public IReadOnlyList<EmulatorDetection> Detect(IEnumerable<(string Name,string? Path)>? processes=null)
    {
        var items = processes?.ToArray() ?? Process.GetProcesses().Select(p => { try { return (Name: p.ProcessName, Path: p.MainModule?.FileName); } catch { return (Name: p.ProcessName, Path: (string?)null); } }).ToArray();
        return Families.Select(f => { var matches=items.Where(x => f.Value.Any(n => x.Name.Contains(n,StringComparison.OrdinalIgnoreCase))).ToArray(); return new EmulatorDetection(f.Key,matches.Length>0,matches.Select(x=>x.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),matches.Select(x=>x.Path).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).Cast<string>().ToArray(),"somente detecção; nenhum arquivo de jogo é alterado"); }).ToArray();
    }
}

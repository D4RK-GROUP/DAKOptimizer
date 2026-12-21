using Microsoft.Win32;
using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed record PrivacyTelemetryState(string Id, string Name, bool Supported, bool? Enabled, RiskLevel Risk, string Detection, string Recommendation);
public sealed record PrivacyTelemetryChangeResult(string Id, bool Supported, bool Confirmed, bool Changed, string Message);

public interface IPrivacyTelemetryBackend
{
    PrivacyTelemetryState Read(string id);
    bool Set(string id, bool enabled);
}

public sealed class WindowsPrivacyTelemetryBackend : IPrivacyTelemetryBackend
{
    private static readonly IReadOnlyDictionary<string, (string Name, string Path, string Value)> Definitions =
        new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["telemetry-allow"] = ("Permissão de diagnóstico", @"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\DataCollection", "AllowTelemetry"),
            ["advertising-id"] = ("ID de publicidade", @"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\AdvertisingInfo", "Enabled")
        };

    public PrivacyTelemetryState Read(string id)
    {
        if (!Definitions.TryGetValue(id, out var d)) return new(id, id, false, null, RiskLevel.Danger, "controle não catalogado", "não alterar");
        if (!OperatingSystem.IsWindows()) return new(id, d.Name, false, null, RiskLevel.Caution, "Windows não disponível", "somente diagnóstico em Windows");
        using var key = Registry.CurrentUser.OpenSubKey(d.Path);
        var value = key?.GetValue(d.Value);
        var enabled = value is int i ? i != 0 : value is long l && l != 0;
        return new(id, d.Name, true, enabled, RiskLevel.Caution, value is null ? "valor não configurado" : $"valor detectado: {value}", "revisar antes de alterar");
    }

    public bool Set(string id, bool enabled)
    {
        if (!Definitions.TryGetValue(id, out var d) || !OperatingSystem.IsWindows()) return false;
        using var key = Registry.CurrentUser.CreateSubKey(d.Path);
        key?.SetValue(d.Value, enabled ? 1 : 0, RegistryValueKind.DWord);
        return true;
    }
}

public sealed class PrivacyTelemetryManager
{
    private readonly IPrivacyTelemetryBackend _backend;
    private readonly ChangeJournal? _journal;
    private readonly BackupStore? _backups;
    public PrivacyTelemetryManager(IPrivacyTelemetryBackend backend, ChangeJournal? journal=null, BackupStore? backups=null) { _backend=backend; _journal=journal; _backups=backups; }
    public IReadOnlyList<PrivacyTelemetryState> Diagnose() => new[] { "telemetry-allow", "advertising-id" }.Select(_backend.Read).ToArray();
    public PrivacyTelemetryChangeResult Set(string id, bool enabled, bool explicitConfirmation)
    {
        var before = _backend.Read(id);
        if (!before.Supported) return new(id, false, explicitConfirmation, false, "Controle não suportado; nenhuma alteração feita.");
        if (before.Risk == RiskLevel.Danger) return new(id, true, explicitConfirmation, false, "Controle de risco alto bloqueado.");
        if (!explicitConfirmation) return new(id, true, false, false, "Confirmação explícita obrigatória.");
        if (before.Enabled == enabled) return new(id, true, true, false, "Estado já corresponde ao solicitado.");
        var backup = _backups?.Save($"privacy-{id}", before);
        if (!_backend.Set(id, enabled)) return new(id, true, true, false, "Backend recusou a alteração.");
        _journal?.Record(new ChangeRecord(Guid.NewGuid().ToString("N"), "PrivacyTelemetry", before.Name, before.Enabled?.ToString() ?? "unset", enabled.ToString(), true, DateTimeOffset.UtcNow, backup));
        return new(id, true, true, true, "Preferência alterada; estado anterior preservado.");
    }
}

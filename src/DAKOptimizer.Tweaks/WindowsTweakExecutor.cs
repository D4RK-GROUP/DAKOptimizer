using Microsoft.Win32;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Tweaks;

public sealed record WindowsTweakOperation(string Id, string Path, string ValueName, string Description, string Module);

/// <summary>Executa somente preferências HKCU explicitamente mapeadas, com journal e backup antes da alteração.</summary>
public sealed class WindowsTweakExecutor
{
    private static readonly IReadOnlyDictionary<string, WindowsTweakOperation> Operations = new Dictionary<string, WindowsTweakOperation>(StringComparer.OrdinalIgnoreCase)
    {
        ["performance.transparency"] = new("performance.transparency", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", "Transparência do Windows", "Performance"),
        ["performance.game-mode"] = new("performance.game-mode", @"Software\Microsoft\GameBar", "AutoGameModeEnabled", "Game Mode do Windows", "Gaming"),
        ["performance.animations"] = new("performance.animations", @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "Animações de janelas", "Performance"),
        ["performance.background-apps"] = new("performance.background-apps", @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", "Aplicativos em segundo plano", "Performance"),
        ["performance.game-bar"] = new("performance.game-bar", @"Software\Microsoft\GameBar", "UseNexusForGameBar", "Game Bar do Windows", "Gaming"),
        ["gaming.capture-overlays"] = new("gaming.capture-overlays", @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", "Captura e overlays de jogos", "Gaming"),
        ["privacy.ad-id"] = new("privacy.ad-id", @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", "ID de publicidade do usuário", "Privacy"),
        ["privacy.activity-history"] = new("privacy.activity-history", @"Software\Microsoft\Windows\CurrentVersion\ActivityFeed", "PublishUserActivities", "Publicação do histórico de atividades", "Privacy"),
        ["privacy.feedback"] = new("privacy.feedback", @"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", "Solicitações de feedback do Windows", "Privacy"),
        ["privacy.tailored-experiences"] = new("privacy.tailored-experiences", @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", "Experiências personalizadas", "Privacy"),
        ["privacy.cloud-content"] = new("privacy.cloud-content", @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", "Conteúdo sugerido do Windows", "Privacy")
    };

    private readonly BackupStore _backups;
    private readonly ChangeJournal _journal;

    public WindowsTweakExecutor(BackupStore backups, ChangeJournal journal)
    {
        _backups = backups ?? throw new ArgumentNullException(nameof(backups));
        _journal = journal ?? throw new ArgumentNullException(nameof(journal));
    }

    public IReadOnlyCollection<string> SupportedIds => Operations.Keys.ToArray();

    public bool Supports(string id) => OperatingSystem.IsWindows() && Operations.ContainsKey(id);

    public TweakState Read(string id)
    {
        if (!Operations.TryGetValue(id, out var operation)) throw new ArgumentException("Ajuste não mapeado.", nameof(id));
        using var key = Registry.CurrentUser.OpenSubKey(operation.Path, writable: false);
        var value = key?.GetValue(operation.ValueName);
        return new(id, value?.ToString(), value is not null);
    }

    public ChangeRecord Apply(string id, bool enabled, bool explicitConfirmation)
    {
        if (!explicitConfirmation) throw new InvalidOperationException("A confirmação explícita é obrigatória.");
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Este executor requer Windows.");
        if (!Operations.TryGetValue(id, out var operation)) throw new ArgumentException("Ajuste não mapeado.", nameof(id));
        var before = Read(id);
        var backup = _backups.Save($"tweak-{id}", before);
        using (var key = Registry.CurrentUser.CreateSubKey(operation.Path)) key.SetValue(operation.ValueName, enabled ? 1 : 0, RegistryValueKind.DWord);
        var after = Read(id);
        var expected = enabled ? "1" : "0";
        if (!after.Exists || !string.Equals(after.Value, expected, StringComparison.Ordinal))
            throw new InvalidOperationException($"O Windows não confirmou a alteração de '{operation.Description}'.");
        var record = new ChangeRecord(Guid.NewGuid().ToString("N"), operation.Module, operation.Description, before.Value ?? "(ausente)", after.Value ?? "(ausente)", true, DateTimeOffset.UtcNow, backup);
        _journal.Record(record);
        return record;
    }

    public bool Restore(ChangeRecord record)
    {
        if (!record.Reversible || !Operations.Values.Any(x => x.Module.Equals(record.Module, StringComparison.OrdinalIgnoreCase) && x.Description.Equals(record.Description, StringComparison.OrdinalIgnoreCase))) return false;
        var operation = Operations.Values.First(x => x.Module.Equals(record.Module, StringComparison.OrdinalIgnoreCase) && x.Description.Equals(record.Description, StringComparison.OrdinalIgnoreCase));
        var current = Read(operation.Id);
        if (current.Value is not null && current.Value != record.After) return false;
        using var key = Registry.CurrentUser.CreateSubKey(operation.Path);
        if (record.Before == "(ausente)") key.DeleteValue(operation.ValueName, false);
        else if (int.TryParse(record.Before, out var value)) key.SetValue(operation.ValueName, value, RegistryValueKind.DWord);
        else return false;
        var after = Read(operation.Id);
        return record.Before == "(ausente)" ? !after.Exists : after.Exists && after.Value == record.Before;
    }
}

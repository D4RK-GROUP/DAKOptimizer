using System.Text.Json;

namespace DAKOptimizer.Core.Recovery;

public sealed record RestorationResult(string ChangeId, bool Restored, string Message);

public sealed class RestorationService
{
    private readonly ChangeJournal _journal;
    private readonly BackupStore _backups;
    private readonly Dictionary<string, Func<ChangeRecord, string?, bool>> _handlers = new(StringComparer.OrdinalIgnoreCase);

    public RestorationService(ChangeJournal journal, BackupStore backups)
    {
        _journal = journal;
        _backups = backups;
    }

    public void Register(string module, Func<ChangeRecord, string?, bool> restore)
    {
        if (string.IsNullOrWhiteSpace(module) || restore is null) throw new ArgumentException("Módulo e restaurador são obrigatórios.");
        _handlers[module] = restore;
    }

    public RestorationResult Restore(string changeId)
    {
        if (string.IsNullOrWhiteSpace(changeId)) return new(changeId, false, "Id de alteração inválido.");
        var record = _journal.Records.LastOrDefault(x => x.Id.Equals(changeId, StringComparison.OrdinalIgnoreCase));
        if (record is null) return new(changeId, false, "Alteração não encontrada.");
        if (!record.Reversible) return new(changeId, false, "Alteração não é restaurável.");
        if (!_handlers.TryGetValue(record.Module, out var handler)) return new(changeId, false, $"Não há restaurador registrado para {record.Module}.");
        string? backup = null;
        if (!string.IsNullOrWhiteSpace(record.BackupPath) && File.Exists(record.BackupPath))
            backup = File.ReadAllText(record.BackupPath);
        return handler(record, backup)
            ? new(changeId, true, "Alteração restaurada.")
            : new(changeId, false, "O restaurador recusou ou não conseguiu aplicar o estado anterior.");
    }

    public T? ReadBackup<T>(ChangeRecord record) =>
        string.IsNullOrWhiteSpace(record.BackupPath) ? default : _backups.Read<T>(record.BackupPath);
}

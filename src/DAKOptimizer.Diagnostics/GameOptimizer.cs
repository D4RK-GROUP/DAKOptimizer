using System.Diagnostics;
using System.Text.Json;
using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed record GameCandidate(string Id, string Name, string? ExecutablePath, string Source, bool IsRunning, int? ProcessId);
public enum GamePriorityMode { Normal, AboveNormal, High }
public sealed record GameProfile(string GameId, string DisplayName, bool PreferHighPriority = false, bool PauseKnownBackgroundProcesses = false, int TargetFps = 0, GamePriorityMode Priority = GamePriorityMode.AboveNormal);
public sealed record GameRecommendation(string Id, string Title, string Explanation, RiskLevel Risk, string Benefit, string Impact, string Reversal, IReadOnlyList<string> Evidence);
public sealed record GameOptimizationState(string GameId, int ProcessId, string PreviousPriority, DateTimeOffset CapturedAt);
public sealed record GameOptimizationSession(string Id, GameCandidate Game, GameProfile Profile, DateTimeOffset StartedAt, bool Changed, string? ChangeId);
public sealed record GameLaunchResult(GameOptimizationSession Session, Process Process);

public interface IGameOptimizationBackend
{
    GameOptimizationState Capture(GameCandidate game);
    bool Apply(GameCandidate game, GameProfile profile);
    bool Restore(GameOptimizationState state);
}

/// <summary>Altera somente a prioridade do processo quando explicitamente solicitado.</summary>
public sealed class ProcessPriorityGameBackend : IGameOptimizationBackend
{
    public GameOptimizationState Capture(GameCandidate game)
    {
        if (!game.ProcessId.HasValue) throw new InvalidOperationException("O jogo não está em execução.");
        using var process = Process.GetProcessById(game.ProcessId.Value);
        return new(game.Id, process.Id, process.PriorityClass.ToString(), DateTimeOffset.UtcNow);
    }

    public bool Apply(GameCandidate game, GameProfile profile)
    {
        if (!profile.PreferHighPriority || !game.ProcessId.HasValue) return false;
        try
        {
            using var process = Process.GetProcessById(game.ProcessId.Value);
            process.PriorityClass = profile.Priority switch
            {
                GamePriorityMode.Normal => ProcessPriorityClass.Normal,
                GamePriorityMode.High => ProcessPriorityClass.High,
                _ => ProcessPriorityClass.AboveNormal
            };
            return true;
        }
        catch { return false; }
    }

    public bool Restore(GameOptimizationState state)
    {
        if (!Enum.TryParse<ProcessPriorityClass>(state.PreviousPriority, true, out var priority)) return false;
        try { using var process = Process.GetProcessById(state.ProcessId); process.PriorityClass = priority; return true; }
        catch { return false; }
    }
}

public sealed class GameProfileStore
{
    private readonly string _directory;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public GameProfileStore(string directory) { _directory = directory ?? throw new ArgumentNullException(nameof(directory)); Directory.CreateDirectory(_directory); }
    public void Save(GameProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.GameId)) throw new ArgumentException("GameId obrigatório.");
        var safe = new string(profile.GameId.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_').ToArray());
        File.WriteAllText(Path.Combine(_directory, safe + ".json"), JsonSerializer.Serialize(profile, Options));
    }
    public GameProfile? Load(string gameId)
    {
        var safe = new string((gameId ?? string.Empty).Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_').ToArray());
        var path = Path.Combine(_directory, safe + ".json");
        return File.Exists(path) ? JsonSerializer.Deserialize<GameProfile>(File.ReadAllText(path), Options) : null;
    }
    public IReadOnlyList<GameProfile> LoadAll() => Directory.EnumerateFiles(_directory, "*.json").Select(p => JsonSerializer.Deserialize<GameProfile>(File.ReadAllText(p), Options)).Where(x => x is not null).Cast<GameProfile>().ToArray();
}

public sealed class GameOptimizer
{
    public const string ModuleName = "GameOptimizer";
    private readonly ChangeJournal _journal;
    private readonly BackupStore _backups;
    private readonly RestorationService _restoration;
    private readonly IGameOptimizationBackend _backend;
    private readonly Dictionary<string, GameOptimizationState> _sessions = new(StringComparer.OrdinalIgnoreCase);

    public GameOptimizer(ChangeJournal journal, BackupStore backups, IGameOptimizationBackend? backend = null)
    {
        _journal = journal; _backups = backups; _backend = backend ?? new ProcessPriorityGameBackend();
        _restoration = new RestorationService(journal, backups);
        _restoration.Register(ModuleName, RestoreFromRecord);
    }
    public RestorationService Restoration => _restoration;

    public IReadOnlyList<GameCandidate> DetectRunningProcesses()
    {
        var result = new List<GameCandidate>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var path = process.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(path) && path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    result.Add(new(Path.GetFileNameWithoutExtension(path), process.ProcessName, path, "running-process", true, process.Id));
            }
            catch { /* processos protegidos não devem impedir a enumeração */ }
            finally { process.Dispose(); }
        }
        return result;
    }

    public IReadOnlyList<GameCandidate> DetectManualExecutables(IEnumerable<string> executablePaths) =>
        (executablePaths ?? throw new ArgumentNullException(nameof(executablePaths))).Where(File.Exists).Select(path => new GameCandidate(Path.GetFileNameWithoutExtension(path), Path.GetFileNameWithoutExtension(path), Path.GetFullPath(path), "manual", false, null)).ToArray();

    /// <summary>Inspeciona appmanifest e diretórios comuns; não inicia processos nem altera arquivos.</summary>
    public IReadOnlyList<GameCandidate> DetectSteamGames(IEnumerable<string>? steamRoots = null)
    {
        var roots = steamRoots ?? DefaultSteamRoots();
        var games = new List<GameCandidate>();
        foreach (var root in roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var common = Path.Combine(root, "steamapps", "common");
            if (!Directory.Exists(common)) continue;
            foreach (var manifest in Directory.EnumerateFiles(Path.Combine(root, "steamapps"), "appmanifest_*.acf"))
            {
                var installDir = ReadAcfValue(manifest, "installdir");
                if (string.IsNullOrWhiteSpace(installDir)) continue;
                var dir = Path.Combine(common, installDir);
                if (!Directory.Exists(dir)) continue;
                var id = Path.GetFileName(dir);
                var name = ReadAcfValue(manifest, "name") ?? id;
                games.Add(new(id, name, FindFirstExecutable(dir), "steam-read-only", false, null));
            }
        }
        return games.GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).ToArray();
    }

    public IReadOnlyList<GameRecommendation> Recommend(GameCandidate game, GameProfile profile, HardwareSnapshot hardware)
    {
        ArgumentNullException.ThrowIfNull(game); ArgumentNullException.ThrowIfNull(profile); ArgumentNullException.ThrowIfNull(hardware);
        var result = new List<GameRecommendation>();
        if (!game.IsRunning) result.Add(new("not-running", "Inicie o jogo antes de aplicar uma sessão", "A detecção do executável é informativa; nenhuma alteração pode ser aplicada a um processo ausente.", RiskLevel.Safe, "Evita mudanças sem alvo.", "Nenhum impacto.", "Não aplicável.", new[] { "Processo não está em execução" }));
        if (profile.PreferHighPriority && game.IsRunning) result.Add(new("priority-above-normal", "Prioridade AboveNormal temporária", "Pode reduzir competição com tarefas em segundo plano, mas não cria desempenho garantido.", RiskLevel.Caution, "Pode melhorar responsividade em CPU saturada.", "Pode atrasar outros processos e exige permissões; não é recomendado como High/Realtime.", "Restaurar a prioridade capturada ao encerrar a sessão.", new[] { $"CPU lógico: {hardware.Threads}", $"Perfil: {profile.GameId}" }));
        if (profile.TargetFps > 0) result.Add(new("fps-cap-advisory", "Limite de FPS como orientação", "O módulo não injeta frames nem altera configurações de jogo; use o limitador nativo do jogo ou do driver.", RiskLevel.Safe, "Pode reduzir consumo e oscilações quando configurado no local apropriado.", "O resultado depende do jogo/driver.", "Remover o limite no jogo ou driver.", new[] { $"Meta informada: {profile.TargetFps} FPS" }));
        return result;
    }

    public GameOptimizationSession ApplyTemporary(GameCandidate game, GameProfile profile, bool confirmed)
    {
        if (!confirmed) return new(string.Empty, game, profile, DateTimeOffset.UtcNow, false, null);
        if (!game.IsRunning || !game.ProcessId.HasValue) throw new InvalidOperationException("O jogo precisa estar em execução.");
        var state = _backend.Capture(game);
        var changed = _backend.Apply(game, profile);
        if (!changed) return new(string.Empty, game, profile, DateTimeOffset.UtcNow, false, null);
        var sessionId = Guid.NewGuid().ToString("N");
        var backup = _backups.Save(sessionId, state);
        _journal.Record(new(sessionId, ModuleName, $"Sessão temporária: {game.Name}", state.PreviousPriority, profile.Priority.ToString(), true, DateTimeOffset.UtcNow, backup));
        _sessions[sessionId] = state;
        return new(sessionId, game, profile, DateTimeOffset.UtcNow, true, sessionId);
    }

    /// <summary>Inicia um executável fornecido pelo usuário e aplica somente o perfil confirmado.</summary>
    public GameLaunchResult LaunchAndOptimize(GameCandidate game, GameProfile profile, bool confirmed)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(profile);
        if (string.IsNullOrWhiteSpace(game.ExecutablePath) || !File.Exists(game.ExecutablePath))
            throw new FileNotFoundException("O executável do jogo não foi encontrado.", game.ExecutablePath);
        var process = Process.Start(new ProcessStartInfo { FileName = game.ExecutablePath, WorkingDirectory = Path.GetDirectoryName(game.ExecutablePath), UseShellExecute = true })
            ?? throw new InvalidOperationException("O Windows não iniciou o executável informado.");
        var running = game with { IsRunning = true, ProcessId = process.Id };
        try
        {
            var session = ApplyTemporary(running, profile, confirmed);
            return new(session, process);
        }
        catch
        {
            try { if (!process.HasExited) process.Kill(); } catch { }
            process.Dispose();
            throw;
        }
    }

    /// <summary>Aguarda o processo e tenta restaurar a sessão registrada, inclusive após encerramento normal.</summary>
    public async Task<RestorationResult> MonitorAndRestoreAsync(GameLaunchResult launch, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(launch);
        await launch.Process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return string.IsNullOrWhiteSpace(launch.Session.Id)
                ? new(string.Empty, true, "O jogo encerrou sem alterações temporárias.")
                : Restore(launch.Session.Id);
        }
        finally { launch.Process.Dispose(); }
    }

    public RestorationResult Restore(string sessionId) => _restoration.Restore(sessionId);

    private bool RestoreFromRecord(ChangeRecord record, string? backup)
    {
        var state = _sessions.TryGetValue(record.Id, out var active) ? active : (backup is null ? null : JsonSerializer.Deserialize<GameOptimizationState>(backup));
        return state is not null && _backend.Restore(state);
    }

    private static IReadOnlyList<string> DefaultSteamRoots() => new[]
    {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Steam")
    };
    private static string? FindFirstExecutable(string dir) => Directory.EnumerateFiles(dir, "*.exe", SearchOption.AllDirectories).Take(20).FirstOrDefault();
    private static string? ReadAcfValue(string path, string key)
    {
        var prefix = "\"" + key + "\"";
        return File.ReadLines(path).Select(x => x.Trim()).Where(x => x.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).Select(x => x.Split('\"', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()).FirstOrDefault();
    }
}

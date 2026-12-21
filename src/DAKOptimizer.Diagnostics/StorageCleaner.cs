using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;

namespace DAKOptimizer.Diagnostics;

public sealed class StorageCleaner
{
    private readonly IReadOnlyList<string> _roots;
    private readonly ChangeJournal? _journal;
    public StorageCleaner(IEnumerable<string>? roots = null, ChangeJournal? journal = null) { _journal = journal; _roots = (roots ?? new[] { Path.GetTempPath(), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp") })
        .Where(Directory.Exists).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public IReadOnlyList<StorageCandidate> Inventory(int maxResults = 200, long maxBytes = 1L * 1024 * 1024 * 1024)
    {
        if (maxResults <= 0 || maxBytes < 0) return Array.Empty<StorageCandidate>();
        var result = new List<StorageCandidate>();
        foreach (var root in _roots)
        {
            try
            {
                foreach (var path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                {
                    if (result.Count >= maxResults) return result;
                    try
                    {
                        var info = new FileInfo(path);
                        if (info.Attributes.HasFlag(FileAttributes.ReparsePoint) || info.Length > maxBytes) continue;
                        result.Add(new(info.FullName, info.Length, info.LastWriteTimeUtc, "arquivo temporário em diretório aprovado"));
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return result;
    }

    public IReadOnlyList<StorageDeletionResult> Delete(IEnumerable<StorageCandidate> candidates, bool explicitConfirmation)
    {
        var output = new List<StorageDeletionResult>();
        foreach (var candidate in candidates.Take(200))
        {
            if (!explicitConfirmation) { output.Add(new(candidate.Path, false, false, "Confirmação explícita obrigatória; nenhum arquivo foi excluído.")); continue; }
            if (!IsApprovedPath(candidate.Path)) { output.Add(new(candidate.Path, true, false, "Caminho fora das pastas temporárias aprovadas.")); continue; }
            try
            {
                if (!File.Exists(candidate.Path)) { output.Add(new(candidate.Path, true, false, "Arquivo não encontrado; inventário pode estar desatualizado.")); continue; }
                var info = new FileInfo(candidate.Path);
                if (info.Attributes.HasFlag(FileAttributes.ReparsePoint)) { output.Add(new(candidate.Path, true, false, "Links/reparse points são bloqueados.")); continue; }
                File.Delete(candidate.Path);
                _journal?.Record(new ChangeRecord(Guid.NewGuid().ToString("N"), "Storage", "Arquivo temporário excluído", candidate.Path, "excluído", false, DateTimeOffset.UtcNow));
                output.Add(new(candidate.Path, true, true, "Arquivo excluído após confirmação."));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { output.Add(new(candidate.Path, true, false, ex.Message)); }
        }
        return output;
    }

    private bool IsApprovedPath(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            return _roots.Any(root => full.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        }
        catch (ArgumentException) { return false; }
    }
}

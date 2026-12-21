using DAKOptimizer.Core;

namespace DAKOptimizer.Diagnostics;

public sealed record PcSmartInput(
    HardwareSnapshot Hardware,
    PerformanceSnapshot Performance,
    IReadOnlyList<ProcessUsage> TopProcesses,
    IReadOnlyList<StorageInfo> Storage);

public sealed record PcSmartRecommendation(
    string Id,
    string Title,
    string Explanation,
    RiskLevel Risk,
    string Benefit,
    string Impact,
    string Reversal,
    IReadOnlyList<string> Evidence,
    bool RequiresConfirmation = true);

/// <summary>Consolida diagnósticos existentes em recomendações conservadoras. Nunca muta o sistema.</summary>
public sealed class PcSmartOptimizer
{
    public IReadOnlyList<PcSmartRecommendation> Analyze(PcSmartInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var result = new List<PcSmartRecommendation>();
        var memory = input.Performance.MemoryUsedPercent;
        if (memory >= 85)
        {
            var heavy = input.TopProcesses.OrderByDescending(x => x.WorkingSetBytes).Take(3)
                .Select(x => $"{x.Name} ({x.WorkingSetBytes / 1024d / 1024d:0} MB)").ToArray();
            result.Add(new("memory-pressure", "Revisar processos de maior consumo de memória",
                "A memória está sob pressão; feche apenas aplicativos que você reconheça ou reduza sua carga antes de iniciar tarefas pesadas.",
                RiskLevel.Safe, "Pode liberar memória para o aplicativo em foco.",
                "A ação pode encerrar trabalho não salvo se feita sem revisão; nenhuma ação é aplicada por este módulo.",
                "Reabrir o aplicativo fechado ou desfazer a mudança manualmente.", heavy));
        }
        if (input.Performance.CpuPercent >= 85)
            result.Add(new("cpu-pressure", "Investigar carga de CPU sustentada",
                "A CPU está ocupada no momento da coleta. Identifique a causa e repita a medição; uma amostra isolada não prova gargalo.",
                RiskLevel.Safe, "Pode reduzir concorrência e melhorar responsividade.",
                "Interromper tarefas legítimas pode atrasar atualizações, renderização ou compilação.",
                "Não há alteração automática; retome o processo ou serviço pausado manualmente.",
                new[] { $"CPU: {input.Performance.CpuPercent:0.0}%" }));
        foreach (var disk in input.Storage.Where(x => x.TotalBytes > 0 && x.FreeBytes * 100d / x.TotalBytes < 15))
            result.Add(new("storage-space-" + disk.Drive.TrimEnd('\\', ':'), "Liberar espaço com revisão manual",
                $"A unidade {disk.Drive} tem menos de 15% livre. Priorize arquivos pessoais e temporários identificados pelo usuário; não apague arquivos automaticamente.",
                RiskLevel.Caution, "Mais espaço livre reduz risco de falhas por falta de espaço.",
                "Excluir o arquivo errado pode causar perda de dados ou quebrar aplicativos.",
                "Restaurar da Lixeira/backup; este módulo não executa exclusões.",
                new[] { $"Livre: {disk.FreeBytes / 1024d / 1024d / 1024d:0.0} GB de {disk.TotalBytes / 1024d / 1024d / 1024d:0.0} GB" }));
        if (result.Count == 0)
            result.Add(new("no-evident-action", "Nenhuma otimização urgente identificada",
                "Os diagnósticos fornecidos não mostram um gargalo claro. Evite ajustes genéricos e meça novamente durante a carga real.",
                RiskLevel.Safe, "Preserva estabilidade e previsibilidade.", "Nenhum impacto: nenhuma alteração é executada.", "Não aplicável.", Array.Empty<string>(), false));
        return result;
    }
}

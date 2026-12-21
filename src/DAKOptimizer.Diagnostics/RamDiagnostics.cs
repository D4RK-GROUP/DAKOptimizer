namespace DAKOptimizer.Diagnostics;

public sealed record RamSnapshot(long TotalBytes, long AvailableBytes, IReadOnlyList<ProcessUsage> TopConsumers, DateTimeOffset CollectedAt)
{
    public long UsedBytes => Math.Max(0, TotalBytes - AvailableBytes);
    public double UsedPercent => TotalBytes <= 0 ? 0 : Math.Clamp(UsedBytes * 100d / TotalBytes, 0, 100);
}

public enum RamHealth { Unknown, Healthy, Elevated, Critical }

public sealed record RamRecommendation(string Code, string Title, string Detail, bool Safe);

public sealed record RamDiagnosis(RamHealth Health, double UsedPercent, long TotalBytes, long AvailableBytes,
    IReadOnlyList<ProcessUsage> TopConsumers, IReadOnlyList<RamRecommendation> Recommendations, DateTimeOffset AnalyzedAt);

public sealed class IntelligentRamDiagnostics
{
    public RamDiagnosis Analyze(RamSnapshot snapshot)
    {
        var recommendations = new List<RamRecommendation>();
        if (snapshot.TotalBytes <= 0)
        {
            recommendations.Add(new("ram.unavailable", "Memória indisponível", "Não foi possível obter a memória física do Windows nesta coleta.", true));
            return new(RamHealth.Unknown, 0, snapshot.TotalBytes, snapshot.AvailableBytes, snapshot.TopConsumers, recommendations, DateTimeOffset.UtcNow);
        }

        var used = snapshot.UsedPercent;
        var health = used >= 90 ? RamHealth.Critical : used >= 75 ? RamHealth.Elevated : RamHealth.Healthy;
        if (health == RamHealth.Critical)
            recommendations.Add(new("ram.pressure", "Pressão crítica de memória", "Feche aplicações que não está usando antes de iniciar cargas pesadas; não é recomendado encerrar processos automaticamente.", true));
        else if (health == RamHealth.Elevated)
            recommendations.Add(new("ram.pressure", "Uso elevado de memória", "Revise os maiores consumidores e aplicações em segundo plano antes de aplicar qualquer ajuste.", true));
        else
            recommendations.Add(new("ram.healthy", "Uso de memória dentro do esperado", "Nenhuma ação automática de memória é necessária nesta coleta.", true));

        if (snapshot.TopConsumers.Count > 0)
        {
            var largest = snapshot.TopConsumers[0];
            recommendations.Add(new("ram.top-consumer", "Maior consumidor identificado", $"{largest.Name} usa aproximadamente {largest.WorkingSetBytes / 1024d / 1024d:0} MB. Verifique o aplicativo antes de encerrá-lo.", true));
        }
        return new(health, used, snapshot.TotalBytes, snapshot.AvailableBytes, snapshot.TopConsumers, recommendations, DateTimeOffset.UtcNow);
    }

    public RamDiagnosis Collect(LiveDiagnostics? live = null, int topLimit = 5)
    {
        var source = live ?? new LiveDiagnostics();
        var memory = source.Memory();
        var processes = source.TopProcesses(topLimit);
        return Analyze(new RamSnapshot(memory.TotalBytes, memory.AvailableBytes, processes, DateTimeOffset.UtcNow));
    }
}

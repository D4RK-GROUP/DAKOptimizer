using DAKOptimizer.Diagnostics;
using DAKOptimizer.Tweaks;
using Xunit;

namespace DAKOptimizer.Tests;

public sealed class RamAndCatalogTests
{
    [Theory]
    [InlineData(100, 20, RamHealth.Critical)]
    [InlineData(100, 30, RamHealth.Elevated)]
    [InlineData(100, 60, RamHealth.Healthy)]
    public void RamDiagnosisClassifiesPressure(long total, long available, RamHealth expected)
    {
        var result = new IntelligentRamDiagnostics().Analyze(new RamSnapshot(total, available, Array.Empty<ProcessUsage>(), DateTimeOffset.UtcNow));
        Assert.Equal(expected, result.Health);
        Assert.InRange(result.UsedPercent, 0, 100);
        Assert.NotEmpty(result.Recommendations);
    }

    [Fact]
    public void RamDiagnosisHandlesUnavailableMemoryWithoutInventingHealth()
    {
        var result = new IntelligentRamDiagnostics().Analyze(new RamSnapshot(0, 0, Array.Empty<ProcessUsage>(), DateTimeOffset.UtcNow));
        Assert.Equal(RamHealth.Unknown, result.Health);
        Assert.Contains(result.Recommendations, x => x.Code == "ram.unavailable");
    }

    [Fact]
    public void RamDiagnosisIdentifiesLargestConsumer()
    {
        var consumers = new[] { new ProcessUsage(1, "browser", 500 * 1024 * 1024, 0), new ProcessUsage(2, "editor", 100, 0) };
        var result = new IntelligentRamDiagnostics().Analyze(new RamSnapshot(1000, 100, consumers, DateTimeOffset.UtcNow));
        Assert.Contains("browser", result.Recommendations.Single(x => x.Code == "ram.top-consumer").Detail);
    }

    [Fact]
    public void CatalogMarksOnlySupportedExecutorAsApplicable()
    {
        var assessments = new TweakCatalog().AssessAll();
        Assert.Contains(assessments, x => x.Definition.Id == "performance.transparency");
        Assert.DoesNotContain(assessments, x => x.Definition.Id == "privacy.ad-id" && x.CanApply);
        Assert.All(assessments.Where(x => !x.CanApply), x => Assert.False(x.Definition.Id == "performance.transparency" && x.Supported));
    }

    [Fact]
    public void CatalogContainsAtLeastEightyDistinctAuditableEntries()
    {
        var entries = new TweakCatalog().All;
        Assert.True(entries.Count >= 80);
        Assert.Equal(entries.Count, entries.Select(x => x.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(entries, x => Assert.False(string.IsNullOrWhiteSpace(x.Description)));
    }
}

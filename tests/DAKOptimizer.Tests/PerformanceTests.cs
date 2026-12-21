using DAKOptimizer.Diagnostics; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class PerformanceTests
{
 [Fact] public void SnapshotUsesValidRanges(){var x=new PerformanceMonitor().Collect();Assert.InRange(x.CpuPercent,0,100);Assert.InRange(x.MemoryUsedPercent,0,100);Assert.True(x.MemoryUsedBytes>=0);Assert.True(x.MemoryAvailableBytes>=0);}
}

using DAKOptimizer.Diagnostics; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class DiagnosticsTests
{
 [Fact] public void ProcessInventoryDoesNotReturnNegativeLimit(){var d=new LiveDiagnostics();Assert.NotNull(d.TopProcesses(5));}
 [Fact] public void StorageInventoryIsSafeToCall(){var d=new LiveDiagnostics();Assert.NotNull(d.Storage());}
 [Fact] public void MemoryProbeReturnsNonNegativeValues(){var m=new LiveDiagnostics().Memory();Assert.True(m.TotalBytes>=0);Assert.True(m.AvailableBytes>=0);}
}

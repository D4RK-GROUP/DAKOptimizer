using DAKOptimizer.Diagnostics; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class SystemInventoryTests
{
 [Fact] public void WindowsDetailsHasArchitecture(){var x=new SystemInventory().Windows();Assert.Contains(x.Architecture,new[]{"x64","x86"});}
 [Fact] public void ScheduledTaskLimitIsRespected(){Assert.True(new SystemInventory().ScheduledTasks(3).Count<=3);}
}

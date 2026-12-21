using DAKOptimizer.Diagnostics; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class WindowsModulesTests
{
 [Theory] [InlineData("WinDefend")] [InlineData("MpsSvc")] [InlineData("wuauserv")]
 public void SecurityServicesAreProtected(string name){Assert.False(new WindowsModules().CanControlService(name));}
 [Fact] public void NetworkProbeRejectsBlankHosts(){var r=new WindowsModules().ProbeHosts(new[]{""," ","localhost"});Assert.Single(r);}
}

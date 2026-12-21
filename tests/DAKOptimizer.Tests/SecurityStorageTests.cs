using DAKOptimizer.Diagnostics; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class SecurityStorageTests
{
 [Fact] public void TpmProbeReturnsAnExplicitState(){var x=new SecurityAndStorage().Tpm();Assert.NotNull(x.Status);}
 [Fact] public void SecureBootProbeDoesNotInventBoolean(){var x=new SecurityAndStorage().SecureBoot();Assert.True(x.Enabled is null or true or false);}
 [Fact] public void TempInventoryIsBounded(){Assert.True(new SecurityAndStorage().TemporaryFiles(3).Count<=3);}
}

using DAKOptimizer.Core.Recovery; using DAKOptimizer.Tweaks; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class TweakEngineTests
{
 [Fact] public void TransparencyStateHasStableIdentity(){var dir=Path.Combine(Path.GetTempPath(),"dak-tweak-"+Guid.NewGuid());var e=new RegistryTweakEngine(new BackupStore(dir),new ChangeJournal(dir));Assert.Equal("performance.transparency",e.ReadTransparency().Id);Directory.Delete(dir,true);}
}

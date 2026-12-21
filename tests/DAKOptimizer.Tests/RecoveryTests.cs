using DAKOptimizer.Core.Recovery; using Xunit;
namespace DAKOptimizer.Tests;
public sealed class RecoveryTests
{
 [Fact] public void JournalPersistsReversibleRecords(){var dir=Path.Combine(Path.GetTempPath(),"dak-"+Guid.NewGuid());var j=new ChangeJournal(dir);j.Record(new("test","tests","sample","old","new",true,DateTimeOffset.UtcNow));var reread=new ChangeJournal(dir);Assert.Single(reread.Records);Assert.True(reread.Records[0].Reversible);Directory.Delete(dir,true);}
 [Fact] public void BackupStoreWritesJson(){var dir=Path.Combine(Path.GetTempPath(),"dak-backup-"+Guid.NewGuid());var b=new BackupStore(dir);var p=b.Save("sample",new {Value=42});Assert.True(File.Exists(p));Assert.Equal(42,b.Read<Sample>(p)!.Value);Directory.Delete(dir,true);}
 private sealed record Sample(int Value);
}

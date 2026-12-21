using Microsoft.Win32; using DAKOptimizer.Core.Recovery;
namespace DAKOptimizer.Tweaks;
public sealed record TweakState(string Id,string? Value,bool Exists);
public sealed class RegistryTweakEngine
{
 private const string TransparencyPath=@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
 private readonly BackupStore _backups; private readonly ChangeJournal _journal;
 public RegistryTweakEngine(BackupStore backups,ChangeJournal journal){_backups=backups;_journal=journal;}
 public TweakState ReadTransparency(){using var k=Registry.CurrentUser.OpenSubKey(TransparencyPath,false);var v=k?.GetValue("EnableTransparency");return new("performance.transparency",v?.ToString(),v is not null);}
 public ChangeRecord ApplyTransparency(bool enabled){var before=ReadTransparency();_backups.Save("performance-transparency",before);using(var k=Registry.CurrentUser.CreateSubKey(TransparencyPath)){k.SetValue("EnableTransparency",enabled?1:0,RegistryValueKind.DWord);}var after=ReadTransparency();var record=new ChangeRecord(Guid.NewGuid().ToString("N"),"Performance","Preferência de transparência do Windows",before.Value??"(ausente)",after.Value??"(ausente)",true,DateTimeOffset.UtcNow);_journal.Record(record);return record;}
 public bool RestoreTransparency(ChangeRecord record){if(!record.Reversible||record.Module!="Performance")return false;var before=ReadTransparency();using(var k=Registry.CurrentUser.CreateSubKey(TransparencyPath)){if(record.Before=="(ausente)")k.DeleteValue("EnableTransparency",false);else if(int.TryParse(record.Before,out var n))k.SetValue("EnableTransparency",n,RegistryValueKind.DWord);else return false;}var after=ReadTransparency();var restored=record.Before=="(ausente)"?!after.Exists:after.Exists&&after.Value==record.Before;return restored&&(before.Value!=after.Value||before.Exists!=after.Exists);}
}

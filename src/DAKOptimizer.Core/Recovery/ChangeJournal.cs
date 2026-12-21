using System.Text.Json;
namespace DAKOptimizer.Core.Recovery;
public sealed record ChangeRecord(string Id,string Module,string Description,string Before,string After,bool Reversible,DateTimeOffset Timestamp,string? BackupPath=null);
public sealed class ChangeJournal
{
    private readonly string _file;
    private readonly List<ChangeRecord> _records = new();
    public ChangeJournal(string? dataDirectory=null){var dir=dataDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DAKOptimizer");Directory.CreateDirectory(dir);_file=Path.Combine(dir,"history.json");Load();}
    public IReadOnlyList<ChangeRecord> Records=>_records.AsReadOnly();
    public void Record(ChangeRecord record){_records.Add(record);Persist();}
    public bool Remove(string id){var count=_records.RemoveAll(x=>x.Id==id);if(count>0)Persist();return count>0;}
    private void Load(){if(!File.Exists(_file))return;try{_records.AddRange(JsonSerializer.Deserialize<List<ChangeRecord>>(File.ReadAllText(_file)) ?? new());}catch{_records.Clear();}}
    private void Persist(){File.WriteAllText(_file,JsonSerializer.Serialize(_records,new JsonSerializerOptions{WriteIndented=true}));}
}

using System.Text.Json;
namespace DAKOptimizer.Core.Recovery;
public sealed class BackupStore
{
    private readonly string _root;
    public BackupStore(string? root=null){_root=root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DAKOptimizer","backups");Directory.CreateDirectory(_root);}
    public string Save(string key,object state){var safe=new string(key.Select(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'?c:'_').ToArray());var path=Path.Combine(_root,$"{DateTime.UtcNow:yyyyMMddHHmmss}_{safe}.json");File.WriteAllText(path,JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true}));return path;}
    public IReadOnlyList<string> List()=>Directory.EnumerateFiles(_root,"*.json").OrderByDescending(x=>x).ToArray();
    public T? Read<T>(string path)=>File.Exists(path)?JsonSerializer.Deserialize<T>(File.ReadAllText(path)):default;
}

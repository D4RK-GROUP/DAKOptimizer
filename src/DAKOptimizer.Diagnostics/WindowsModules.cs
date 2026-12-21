using System.Diagnostics; using System.Net.NetworkInformation; using System.ServiceProcess;
namespace DAKOptimizer.Diagnostics;
public sealed record AppxPackage(string Name,string FullName,string Publisher,string Version);
public sealed record NetworkProbe(string Host,bool Reachable,long? RoundtripMs,string Error);
public sealed class WindowsModules
{
 private static readonly HashSet<string> ProtectedServices=new(StringComparer.OrdinalIgnoreCase){"WinDefend","MpsSvc","wuauserv","RpcSs","DcomLaunch","Dhcp","Dnscache","EventLog","PlugPlay","BFE"};
 public bool CanControlService(string name)=>!string.IsNullOrWhiteSpace(name)&&!ProtectedServices.Contains(name);
 public void StartService(string name){if(!CanControlService(name))throw new InvalidOperationException("Serviço protegido ou nome inválido.");using var s=new ServiceController(name);s.Start();s.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(20));}
 public void StopService(string name){if(!CanControlService(name))throw new InvalidOperationException("Serviço protegido ou nome inválido.");using var s=new ServiceController(name);s.Stop();s.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(20));}
 public IReadOnlyList<NetworkProbe> ProbeHosts(IEnumerable<string> hosts){var r=new List<NetworkProbe>();foreach(var host in hosts.Where(x=>!string.IsNullOrWhiteSpace(x)).Take(10)){using var p=new Ping();try{var reply=p.Send(host,3000);r.Add(new(host,reply.Status==IPStatus.Success,reply.RoundtripTime,reply.Status.ToString()));}catch(Exception e){r.Add(new(host,false,null,e.Message));}}return r;}
 public IReadOnlyList<AppxPackage> AppxPackages(){var psi=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -Command \"Get-AppxPackage | Select-Object Name,PackageFullName,Publisher,Version | ConvertTo-Json -Compress\""){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};try{using var p=Process.Start(psi)!;var json=p.StandardOutput.ReadToEnd();p.WaitForExit(10000);if(string.IsNullOrWhiteSpace(json))return Array.Empty<AppxPackage>();if(json.TrimStart().StartsWith("["))return System.Text.Json.JsonSerializer.Deserialize<List<AppxPackage>>(json)??new();var one=System.Text.Json.JsonSerializer.Deserialize<AppxPackage>(json);return one is null?Array.Empty<AppxPackage>():new[]{one};}catch{return Array.Empty<AppxPackage>();}}
}

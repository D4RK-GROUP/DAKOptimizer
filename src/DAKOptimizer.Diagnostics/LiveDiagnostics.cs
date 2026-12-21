using System.Diagnostics; using System.Management; using System.ServiceProcess;
namespace DAKOptimizer.Diagnostics;
public sealed record ProcessUsage(int Id,string Name,long WorkingSetBytes,double CpuPercent);
public sealed record ServiceInfo(string Name,string DisplayName,string Status,string StartType,string[] Dependencies,bool Protected);
public sealed record StartupEntry(string Name,string Command,string Location);
public sealed record StorageInfo(string Drive,string FileSystem,long TotalBytes,long FreeBytes);
public sealed class LiveDiagnostics
{
 public IReadOnlyList<ProcessUsage> TopProcesses(int limit=20){var list=new List<ProcessUsage>();foreach(var p in Process.GetProcesses()){try{list.Add(new(p.Id,p.ProcessName,p.WorkingSet64,0));}catch{}}return list.OrderByDescending(x=>x.WorkingSetBytes).Take(Math.Max(1,limit)).ToArray();}
 public IReadOnlyList<ServiceInfo> Services(){var protectedNames=new HashSet<string>(StringComparer.OrdinalIgnoreCase){"WinDefend","MpsSvc","wuauserv","RpcSs","DcomLaunch","Dhcp","Dnscache","EventLog","PlugPlay"};return ServiceController.GetServices().Select(s=>new ServiceInfo(s.ServiceName,s.DisplayName,s.Status.ToString(),s.StartType.ToString(),s.ServicesDependedOn.Select(d=>d.ServiceName).ToArray(),protectedNames.Contains(s.ServiceName))).OrderBy(x=>x.DisplayName).ToArray();}
 public IReadOnlyList<StartupEntry> StartupEntries(){var result=new List<StartupEntry>();foreach(var root in new[]{Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"),Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")}){if(root is null)continue;using(root)foreach(var name in root.GetValueNames())result.Add(new(name,root.GetValue(name)?.ToString()??"Não identificado",root.Name));}return result;}
 public IReadOnlyList<StorageInfo> Storage(){return DriveInfo.GetDrives().Where(d=>d.IsReady).Select(d=>new StorageInfo(d.Name,d.DriveFormat,d.TotalSize,d.AvailableFreeSpace)).ToArray();}
 public (long TotalBytes,long AvailableBytes) Memory(){try{using var q=new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");foreach(ManagementObject o in q.Get())return(Convert.ToInt64(o["TotalVisibleMemorySize"])*1024,Convert.ToInt64(o["FreePhysicalMemory"])*1024);}catch{}return(0,0);}
}

using System.Management; using DAKOptimizer.Core;
namespace DAKOptimizer.Diagnostics;
public sealed record HardwareSnapshot(string OsVersion,string OsBuild,string Manufacturer,string Model,string CpuName,int Cores,int Threads,double RamGb,IReadOnlyList<string> Gpus,IReadOnlyList<string> Disks,DateTimeOffset CollectedAt);
public sealed class HardwareSnapshotProvider
{
 public HardwareSnapshot Collect(){string Q(string q,string field){try{using var s=new ManagementObjectSearcher(q);foreach(ManagementObject o in s.Get())return o[field]?.ToString()??"Não identificado";}catch{}return "Não identificado";}
  var gpus=Many("SELECT Name FROM Win32_VideoController","Name");var disks=Many("SELECT Model FROM Win32_DiskDrive","Model");double ram=0;try{using var s=new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");foreach(ManagementObject o in s.Get())ram=Convert.ToDouble(o["TotalVisibleMemorySize"])/1024/1024;}catch{}
  return new(Q("SELECT Caption FROM Win32_OperatingSystem","Caption"),Q("SELECT BuildNumber FROM Win32_OperatingSystem","BuildNumber"),Q("SELECT Manufacturer FROM Win32_ComputerSystem","Manufacturer"),Q("SELECT Model FROM Win32_ComputerSystem","Model"),Q("SELECT Name FROM Win32_Processor","Name"),Convert.ToInt32(Q("SELECT NumberOfCores FROM Win32_Processor","NumberOfCores") is var c&&int.TryParse(c,out var ci)?ci:0),Environment.ProcessorCount,Math.Round(ram,2),gpus,disks,DateTimeOffset.UtcNow);}
 private static IReadOnlyList<string> Many(string q,string field){var r=new List<string>();try{using var s=new ManagementObjectSearcher(q);foreach(ManagementObject o in s.Get()){var v=o[field]?.ToString();if(!string.IsNullOrWhiteSpace(v))r.Add(v);}}catch{}return r;}
}

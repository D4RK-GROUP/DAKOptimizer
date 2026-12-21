using System.Diagnostics; using System.Management;
namespace DAKOptimizer.Diagnostics;
public sealed record PerformanceSnapshot(double CpuPercent,double MemoryUsedPercent,long MemoryUsedBytes,long MemoryAvailableBytes,long ReadBytesPerSecond,long WriteBytesPerSecond,DateTimeOffset CollectedAt);
public sealed class PerformanceMonitor
{
 private DateTime _last=DateTime.UtcNow; private long _lastRead; private long _lastWrite;
 public PerformanceSnapshot Collect(){var mem=new LiveDiagnostics().Memory();var used=mem.TotalBytes>0?mem.TotalBytes-mem.AvailableBytes:0;var cpu=0d;try{using var q=new ManagementObjectSearcher("SELECT LoadPercentage FROM Win32_Processor");var values=q.Get().Cast<ManagementObject>().Select(x=>Convert.ToDouble(x["LoadPercentage"])).ToArray();if(values.Length>0)cpu=Math.Round(values.Average(),1);}catch{}long read=0,write=0;try{using var q=new ManagementObjectSearcher("SELECT DiskReadBytesPerSec,DiskWriteBytesPerSec FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk WHERE Name='_Total'");foreach(ManagementObject o in q.Get()){read=Convert.ToInt64(o["DiskReadBytesPerSec"]??0);write=Convert.ToInt64(o["DiskWriteBytesPerSec"]??0);}}catch{}var elapsed=(DateTime.UtcNow-_last).TotalSeconds;var snapshot=new PerformanceSnapshot(cpu,mem.TotalBytes>0?Math.Round(used*100d/mem.TotalBytes,1):0,used,mem.AvailableBytes,elapsed>0?Math.Max(0,(long)(read)):0,elapsed>0?Math.Max(0,(long)(write)):0,DateTimeOffset.UtcNow);_last=DateTime.UtcNow;_lastRead=read;_lastWrite=write;return snapshot;}
}

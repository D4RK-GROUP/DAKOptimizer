using System.Diagnostics; using System.Management;
namespace DAKOptimizer.Diagnostics;
public sealed record WindowsDetails(string Caption,string Edition,string Version,string Build,string Architecture,string InstallDate);
public sealed record ScheduledTaskInfo(string TaskPath,string State,string Author,bool Enabled);
public sealed class SystemInventory
{
 public WindowsDetails Windows(){string Q(string field){try{using var q=new ManagementObjectSearcher("SELECT "+field+" FROM Win32_OperatingSystem");foreach(ManagementObject o in q.Get())return o[field]?.ToString()??"Não identificado";}catch{}return "Não identificado";}return new(Q("Caption"),Q("OperatingSystemSKU"),Q("Version"),Q("BuildNumber"),Environment.Is64BitOperatingSystem?"x64":"x86",Q("InstallDate"));}
 public IReadOnlyList<ScheduledTaskInfo> ScheduledTasks(int limit=200){var psi=new ProcessStartInfo("schtasks.exe",$"/Query /FO CSV /NH"){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};try{using var p=Process.Start(psi)!;var lines=p.StandardOutput.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries);p.WaitForExit(10000);return lines.Skip(1).Take(limit).Select(l=>l.Trim().Trim('"').Split("\",\"",StringSplitOptions.None)).Where(a=>a.Length>=3).Select(a=>new ScheduledTaskInfo(a[0],a.Length>2?a[2]:"Unknown",a.Length>3?a[3]:"Unknown",true)).ToArray();}catch{return Array.Empty<ScheduledTaskInfo>();}}
}

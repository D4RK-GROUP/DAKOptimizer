using System.Diagnostics; using System.Management;
namespace DAKOptimizer.Diagnostics;
public sealed record TpmInfo(bool Present,string Version,string Manufacturer,string Status,string Error);
public sealed record SecureBootInfo(bool? Enabled,string Detail);
public sealed record TempFileInfo(string Path,long SizeBytes,DateTime LastWriteUtc);
public sealed class SecurityAndStorage
{
 public TpmInfo Tpm(){try{using var q=new ManagementObjectSearcher(@"ROOT\CIMV2\Security\MicrosoftTpm","SELECT IsEnabled_InitialValue,SpecVersion,ManufacturerIdTxt FROM Win32_Tpm");foreach(ManagementObject o in q.Get())return new(true,o["SpecVersion"]?.ToString()??"Não identificado",o["ManufacturerIdTxt"]?.ToString()??"Não identificado",o["IsEnabled_InitialValue"]?.ToString()??"Não identificado","");return new(false,"Não identificado","Não identificado","Não encontrado","");}catch(Exception e){return new(false,"Não identificado","Não identificado","Indisponível",e.Message);}}
 public SecureBootInfo SecureBoot(){var psi=new ProcessStartInfo("powershell.exe","-NoProfile -NonInteractive -Command \"try { if (Confirm-SecureBootUEFI) { 'true' } else { 'false' } } catch { 'unknown' }\""){UseShellExecute=false,RedirectStandardOutput=true,CreateNoWindow=true};try{using var p=Process.Start(psi)!;var o=p.StandardOutput.ReadToEnd().Trim();p.WaitForExit(5000);return o switch{"true"=>new(true,"Confirm-SecureBootUEFI"),"false"=>new(false,"Confirm-SecureBootUEFI"),_=>new(null,"Não disponível neste firmware ou sem suporte")};}catch(Exception e){return new(null,e.Message);}}
 public IReadOnlyList<TempFileInfo> TemporaryFiles(long maxResults=200){var roots=new[]{Path.GetTempPath(),Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\Temp"}.Where(Directory.Exists);var r=new List<TempFileInfo>();foreach(var root in roots){try{foreach(var f in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)){try{var i=new FileInfo(f);r.Add(new(f,i.Length,i.LastWriteTimeUtc));if(r.Count>=maxResults)return r; }catch{}}}catch{}}return r;}
}

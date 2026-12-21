using System.Windows; using System.Windows.Controls; using DAKOptimizer.Core.Recovery; using DAKOptimizer.Diagnostics; using DAKOptimizer.Tweaks; namespace DAKOptimizer.App;
public partial class MainWindow:Window
{
 readonly SystemProbe probe=new(); readonly TweakCatalog catalog=new(); readonly SecurityAndStorage security=new(); readonly IntelligentRamDiagnostics ram=new(); readonly RegistryTweakEngine tweakEngine=new(new BackupStore(),new ChangeJournal());
 public MainWindow(){InitializeComponent();Loaded+=async (_,_)=>await LoadSkullAsync();Refresh();} async System.Threading.Tasks.Task LoadSkullAsync(){try{await SkullView.EnsureCoreWebView2Async();var path=System.IO.Path.Combine(AppContext.BaseDirectory,"assets","skull","skull.html");SkullView.Source=new Uri(path);}catch{}}
 void Refresh()
 {
  var s=probe.Collect(); var tpm=security.Tpm(); var boot=security.SecureBoot(); var diagnosis=ram.Collect();
  SystemText.Text=$"Windows: {s.WindowsVersion}\nArquitetura: {s.Architecture}\nComputador: {s.Machine}\nProcessadores: {s.LogicalProcessors}\nMemória total: {s.TotalMemoryGb:0.00} GB\nPlano de energia: {s.PowerPlan}\nColetado: {s.CollectedAt.ToLocalTime():G}";
  SecurityText.Text=$"TPM: {(tpm.Present ? "presente" : "não encontrado/indisponível")} | Versão: {tpm.Version} | Estado: {tpm.Status}\nSecure Boot: {(boot.Enabled is true ? "habilitado" : boot.Enabled is false ? "desabilitado" : "indisponível")} | {boot.Detail}";
  RamText.Text=$"RAM: {diagnosis.UsedPercent:0.0}% usada ({diagnosis.AvailableBytes/1024d/1024d/1024d:0.00} GB disponíveis) | Estado: {diagnosis.Health}\nRecomendação: {diagnosis.Recommendations.FirstOrDefault()?.Detail}";
  TweakList.Items.Clear(); foreach(var item in catalog.AssessAll(tweakEngine)) TweakList.Items.Add(new TextBlock{Text=$"[{item.Definition.Risk.ToString().ToUpper()}] {item.Definition.Name} — {(item.Supported ? item.CurrentState : "indisponível nesta plataforma")}; {item.Detection}. Aplicável: {(item.CanApply ? "sim, com confirmação e backup" : "não")}",Margin=new Thickness(0,4,0,4),TextWrapping=TextWrapping.Wrap});
  SentinelText.Text=$"Diagnóstico: {diagnosis.Health.ToString().ToUpper()}\nTPM: {(tpm.Present ? "PRESENTE" : "NÃO CONFIRMADO")}\nSecure Boot: {(boot.Enabled is true ? "ATIVO" : boot.Enabled is false ? "INATIVO" : "NÃO CONFIRMADO")}\nNenhuma alteração aplicada nesta sessão.";
 }
 void Refresh_Click(object sender,RoutedEventArgs e)=>Refresh();
}

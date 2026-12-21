using System.Windows;
using System.Windows.Controls;
using DAKOptimizer.Core.Recovery;
using DAKOptimizer.Diagnostics;
using DAKOptimizer.Tweaks;

namespace DAKOptimizer.App;

public partial class MainWindow : Window
{
    private readonly SystemProbe _probe = new();
    private readonly SecurityAndStorage _security = new();
    private readonly IntelligentRamDiagnostics _ram = new();
    private readonly HardwareSnapshotProvider _hardware = new();
    private readonly PerformanceMonitor _performance = new();
    private readonly LiveDiagnostics _live = new();
    private readonly TweakCatalog _catalog = new();
    private readonly ChangeJournal _journal = new();
    private readonly BackupStore _backups = new();
    private readonly RegistryTweakEngine _tweakEngine;
    private readonly GameOptimizer _gameOptimizer;

    public MainWindow()
    {
        InitializeComponent();
        _tweakEngine = new RegistryTweakEngine(_backups, _journal);
        _gameOptimizer = new GameOptimizer(_journal, _backups);
        Loaded += async (_, _) =>
        {
            await LoadSkullAsync();
            Refresh();
            RefreshHistory();
            ScanGames();
        };
    }

    private async System.Threading.Tasks.Task LoadSkullAsync()
    {
        try
        {
            await SkullView.EnsureCoreWebView2Async();
            var path = System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "skull", "skull.html");
            SkullView.Source = new Uri(path);
        }
        catch
        {
            SentinelText.Text = "Caveira local indisponível nesta sessão; diagnóstico continua funcional.";
        }
    }

    private void Refresh()
    {
        var snapshot = _probe.Collect();
        var tpm = _security.Tpm();
        var boot = _security.SecureBoot();
        var diagnosis = _ram.Collect();
        SystemText.Text = $"Windows: {snapshot.WindowsVersion}\nArquitetura: {snapshot.Architecture}\nComputador: {snapshot.Machine}\nProcessadores: {snapshot.LogicalProcessors}\nMemória total: {snapshot.TotalMemoryGb:0.00} GB\nPlano de energia: {snapshot.PowerPlan}\nColetado: {snapshot.CollectedAt.ToLocalTime():G}";
        SecurityText.Text = $"TPM: {(tpm.Present ? "presente" : "não encontrado/indisponível")} | Versão: {tpm.Version} | Estado: {tpm.Status}\nSecure Boot: {(boot.Enabled is true ? "habilitado" : boot.Enabled is false ? "desabilitado" : "indisponível")} | {boot.Detail}";
        RamText.Text = $"RAM: {diagnosis.UsedPercent:0.0}% usada ({diagnosis.AvailableBytes / 1024d / 1024d / 1024d:0.00} GB disponíveis) | Estado: {diagnosis.Health}\nRecomendação: {diagnosis.Recommendations.FirstOrDefault()?.Detail}";
        TweakList.Items.Clear();
        foreach (var item in _catalog.AssessAll(_tweakEngine))
            TweakList.Items.Add(new TextBlock { Text = $"[{item.Definition.Risk.ToString().ToUpperInvariant()}] {item.Definition.Name} — {(item.Supported ? item.CurrentState : "indisponível nesta plataforma")}; {item.Detection}. Aplicável: {(item.CanApply ? "sim, com confirmação e backup" : "não")}", Margin = new Thickness(0, 4, 0, 4), TextWrapping = TextWrapping.Wrap });
        SentinelText.Text = $"Diagnóstico: {diagnosis.Health.ToString().ToUpperInvariant()}\nTPM: {(tpm.Present ? "PRESENTE" : "NÃO CONFIRMADO")}\nSecure Boot: {(boot.Enabled is true ? "ATIVO" : boot.Enabled is false ? "INATIVO" : "NÃO CONFIRMADO")}\nNenhuma alteração aplicada nesta sessão.";
    }

    private void RunSmart_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var hardware = _hardware.Collect();
            var performance = _performance.Collect();
            var processes = _live.TopProcesses(10);
            var storage = _live.Storage();
            var recommendations = new PcSmartOptimizer().Analyze(new PcSmartInput(hardware, performance, processes, storage));
            SmartSummary.Text = $"{hardware.CpuName} | {hardware.Cores} núcleos / {hardware.Threads} threads | RAM {hardware.RamGb:0.0} GB\nCPU medida: {performance.CpuPercent:0.0}% | RAM medida: {performance.MemoryUsedPercent:0.0}%\nGPU: {string.Join(", ", hardware.Gpus.DefaultIfEmpty("indisponível"))}\nArmazenamento monitorado: {storage.Count} unidade(s) | Coleta: {performance.CollectedAt.ToLocalTime():G}";
            SmartList.Items.Clear();
            foreach (var item in recommendations)
                SmartList.Items.Add(new TextBlock { Text = $"[{item.Risk.ToString().ToUpperInvariant()}] {item.Title}\n{item.Explanation}\nBenefício: {item.Benefit}\nImpacto: {item.Impact}\nEvidência: {string.Join("; ", item.Evidence.DefaultIfEmpty("nenhuma evidência adicional"))}", Margin = new Thickness(0, 8, 0, 8), TextWrapping = TextWrapping.Wrap });
        }
        catch (Exception ex)
        {
            SmartSummary.Text = $"A análise não pôde ser concluída: {ex.Message}";
        }
    }

    private void ScanGames_Click(object sender, RoutedEventArgs e) => ScanGames();

    private void ScanGames()
    {
        try
        {
            var steam = _gameOptimizer.DetectSteamGames();
            var running = _gameOptimizer.DetectRunningProcesses();
            var all = steam.Concat(running).GroupBy(x => x.Id, StringComparer.OrdinalIgnoreCase).Select(x => x.First()).OrderBy(x => x.Name).ToArray();
            GameStatus.Text = $"{all.Length} candidato(s) detectado(s): {steam.Count} Steam e {running.Count} processos acessíveis. A detecção não altera arquivos.";
            GameList.Items.Clear();
            LibraryList.Items.Clear();
            foreach (var game in all)
            {
                var text = $"{game.Name}\nID: {game.Id} | Origem: {game.Source}\nExecutável: {game.ExecutablePath ?? "indisponível"} | Processo: {(game.ProcessId?.ToString() ?? "não iniciado")}";
                GameList.Items.Add(new TextBlock { Text = text, Margin = new Thickness(0, 6, 0, 6), TextWrapping = TextWrapping.Wrap });
                LibraryList.Items.Add(new TextBlock { Text = text, Margin = new Thickness(0, 6, 0, 6), TextWrapping = TextWrapping.Wrap });
            }
        }
        catch (Exception ex)
        {
            GameStatus.Text = $"A detecção não pôde ser concluída: {ex.Message}";
        }
    }

    private void RefreshHistory_Click(object sender, RoutedEventArgs e) => RefreshHistory();

    private void RefreshHistory()
    {
        HistoryList.Items.Clear();
        if (_journal.Records.Count == 0)
        {
            HistoryList.Items.Add(new TextBlock { Text = "Nenhuma alteração registrada.", Margin = new Thickness(0, 8, 0, 8) });
            return;
        }
        foreach (var record in _journal.Records.OrderByDescending(x => x.Timestamp))
            HistoryList.Items.Add(new TextBlock { Text = $"{record.Timestamp.ToLocalTime():G} | {record.Module} | {record.Description}\nAntes: {record.Before} | Depois: {record.After}\nRestaurável: {(record.Reversible ? "sim" : "não")} | ID: {record.Id}", Margin = new Thickness(0, 8, 0, 8), TextWrapping = TextWrapping.Wrap });
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out var index) && index >= 0 && index < MainTabs.Items.Count)
            MainTabs.SelectedIndex = index;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();
}

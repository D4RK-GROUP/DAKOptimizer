using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using DrawingIcon = System.Drawing.Icon;
using Button = System.Windows.Controls.Button;
using Image = System.Windows.Controls.Image;
using MessageBox = System.Windows.MessageBox;
using File = System.IO.File;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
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
    private readonly WindowsTweakExecutor _windowsTweakExecutor;
    private readonly NetworkOptimizer _networkOptimizer;
    private GeminiDiagnosticClient _gemini;
    private readonly GameOptimizer _gameOptimizer;
    private readonly GameProfileStore _profiles;
    private GameCandidate? _selectedGame;
    private GameLaunchResult? _activeLaunch;

    public MainWindow()
    {
        InitializeComponent();
        _tweakEngine = new RegistryTweakEngine(_backups, _journal);
        _windowsTweakExecutor = new WindowsTweakExecutor(_backups, _journal);
        _networkOptimizer = new NetworkOptimizer(journal: _journal);
        _gemini = new GeminiDiagnosticClient(apiKey: GeminiSettingsStore.Load());
        _gameOptimizer = new GameOptimizer(_journal, _backups);
        _profiles = new GameProfileStore(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DAKOptimizer", "profiles"));
        CatalogCategoryBox.Items.Add("Todas as categorias");
        foreach (var category in _catalog.All.Select(x => x.Category).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x)) CatalogCategoryBox.Items.Add(category);
        CatalogCategoryBox.SelectedIndex = 0;
        Loaded += async (_, _) =>
        {
            try
            {
                await LoadSkullAsync();
                Refresh();
                RefreshHistory();
                ScanGames();
                RunSmart_Click(this, new RoutedEventArgs());
            }
            catch (Exception ex)
            {
                App.WriteCrashLog("MainWindow.Loaded", ex);
                SentinelText.Text = "A interface abriu, mas a coleta inicial falhou. Consulte o log em %LOCALAPPDATA%\\DAKOptimizer\\startup-error.log.";
                GameStatus.Text = $"Falha na inicialização: {ex.Message}";
            }
        };
    }

    private async Task LoadSkullAsync()
    {
        try
        {
            await SkullView.EnsureCoreWebView2Async();
            SkullView.Source = new Uri(System.IO.Path.Combine(AppContext.BaseDirectory, "assets", "skull", "skull.html"));
        }
        catch { SentinelText.Text = "Caveira local indisponível nesta sessão; diagnóstico continua funcional."; }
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
        CatalogCountText.Text = _catalog.All.Count.ToString();
        RefreshCatalogView();
        SentinelText.Text = $"Diagnóstico: {diagnosis.Health.ToString().ToUpperInvariant()}\nTPM: {(tpm.Present ? "PRESENTE" : "NÃO CONFIRMADO")}\nSecure Boot: {(boot.Enabled is true ? "ATIVO" : boot.Enabled is false ? "INATIVO" : "NÃO CONFIRMADO")}\nNenhuma alteração aplicada nesta sessão.";
    }

    private void RefreshCatalogView()
    {
        if (TweakList is null) return;
        var query = CatalogSearchBox?.Text?.Trim() ?? string.Empty;
        var category = CatalogCategoryBox?.SelectedItem?.ToString();
        var assessments = _catalog.AssessAll(_tweakEngine).Where(x => string.IsNullOrWhiteSpace(query)
            || x.Definition.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
            || x.Definition.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
            || x.Definition.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(category) && category != "Todas as categorias") assessments = assessments.Where(x => x.Definition.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
        TweakList.Items.Clear();
        var items = assessments.ToArray();
        if (items.Length == 0) { TweakList.Items.Add(new TextBlock { Text = "Nenhuma entrada corresponde ao filtro atual.", Foreground = (System.Windows.Media.Brush)FindResource("Muted"), Margin = new Thickness(0, 8, 0, 8) }); return; }
        foreach (var item in items)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
            panel.Children.Add(new TextBlock { Text = $"[{item.Capability}] {item.Definition.Name} · {item.Definition.Category}", FontWeight = FontWeights.SemiBold });
            panel.Children.Add(new TextBlock { Text = $"{item.Definition.Description}\nEstado: {(item.Supported ? item.CurrentState : "indisponível nesta plataforma")} · Risco: {item.Definition.Risk}\nCapacidade: {item.Detection}", Margin = new Thickness(0, 4, 0, 4), TextWrapping = TextWrapping.Wrap });
            if (item.CanApply && (_windowsTweakExecutor.Supports(item.Definition.Id) || item.Definition.Id == "network.dns-cache"))
            {
                var apply = new Button { Content = "APLICAR COM CONFIRMAÇÃO", Tag = item, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 6, 12, 6) };
                apply.Click += ApplyCatalogTweak_Click;
                panel.Children.Add(apply);
            }
            else
                panel.Children.Add(new TextBlock { Text = item.Capability switch { TweakCapability.ReadOnly => "Somente diagnóstico", TweakCapability.Partial => "Parcial: ação limitada ou sem restauração de valor", TweakCapability.Planned => "Planejado: executor ainda não conectado", _ => "Sem executor nesta plataforma" }, Foreground = (System.Windows.Media.Brush)FindResource("Muted") });
            TweakList.Items.Add(panel);
        }
    }

    private void ApplyCatalogTweak_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TweakAssessment item }) return;
        var warning = item.Definition.Id == "network.dns-cache" ? "Esta ação limpa o cache DNS e não possui restauração de valor." : $"Risco: {item.Definition.Risk}. Um backup será salvo antes da alteração.";
        if (MessageBox.Show($"Aplicar '{item.Definition.Name}'?\n\n{item.Definition.Description}\n\n{warning}", "Confirmar otimização", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            if (item.Definition.Id == "network.dns-cache")
            {
                if (!_networkOptimizer.FlushDns(true)) throw new InvalidOperationException("ipconfig /flushdns retornou erro.");
                GameStatus.Text = "Cache DNS limpo com sucesso. Esta operação não possui restauração de valor.";
            }
            else
            {
                var record = _windowsTweakExecutor.Apply(item.Definition.Id, enabled: false, explicitConfirmation: true);
                GameStatus.Text = $"Aplicado: {record.Description}. Backup salvo e verificação concluída.";
            }
            Refresh();
            RefreshHistory();
        }
        catch (Exception ex) { MessageBox.Show($"Não foi possível aplicar o ajuste:\n{ex.Message}", "Falha na otimização", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void CatalogSearchChanged(object sender, TextChangedEventArgs e) => RefreshCatalogView();
    private void CatalogCategoryChanged(object sender, SelectionChangedEventArgs e) => RefreshCatalogView();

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
            DashboardRecommendationList.Items.Clear();
            foreach (var item in recommendations)
            {
                var detail = $"[{item.Risk.ToString().ToUpperInvariant()}] {item.Title}\n{item.Explanation}\nBenefício: {item.Benefit}\nImpacto: {item.Impact}\nEvidência: {string.Join("; ", item.Evidence.DefaultIfEmpty("nenhuma evidência adicional"))}\nAção: {(item.RequiresConfirmation ? "informativa ou exige confirmação" : "somente informativa")}";
                var card = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
                card.Children.Add(new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap });
                if (item.RequiresConfirmation && item.Id is "memory-pressure" or "cpu-pressure")
                {
                    var action = new Button { Content = "ABRIR GERENCIADOR DE TAREFAS", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 5, 0, 0) };
                    action.Click += (_, _) => OpenTaskManager();
                    card.Children.Add(action);
                }
                SmartList.Items.Add(card);
                if (DashboardRecommendationList.Items.Count < 3) DashboardRecommendationList.Items.Add(new TextBlock { Text = $"{item.Title}\n{item.Explanation}\nEstado: {(item.RequiresConfirmation ? "requer confirmação ou é informativa" : "somente informativa")}", Margin = new Thickness(0, 7, 0, 7), TextWrapping = TextWrapping.Wrap });
            }
        }
        catch (Exception ex) { SmartSummary.Text = $"A análise não pôde ser concluída: {ex.Message}"; DashboardRecommendationList.Items.Clear(); DashboardRecommendationList.Items.Add(new TextBlock { Text = "Não foi possível obter recomendações nesta coleta.", Foreground = (System.Windows.Media.Brush)FindResource("Warning") }); }
    }

    private void ApplySafeOptimization_Click(object sender, RoutedEventArgs e)
    {
        if (!OperatingSystem.IsWindows()) { SmartSummary.Text = "A otimização segura requer Windows."; return; }
        if (MessageBox.Show("Aplicar otimização segura?\n\n• Ativar Game Mode\n• Desativar transparência\n• Desativar ID de publicidade\n\nCada alteração terá backup e poderá ser restaurada pelo histórico.", "Confirmar otimização segura", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        var results = new List<string>();
        foreach (var (id, enabled) in new[] { ("performance.game-mode", true), ("performance.transparency", false), ("privacy.ad-id", false) })
        {
            try { _windowsTweakExecutor.Apply(id, enabled, true); results.Add(id + ": aplicado"); }
            catch (Exception ex) { results.Add(id + ": falhou (" + ex.Message + ")"); }
        }
        SmartSummary.Text += "\n\nOTIMIZAÇÃO EXECUTADA:\n" + string.Join("\n", results);
        RefreshHistory();
        RefreshCatalogView();
    }

    private async void AskGemini_Click(object sender, RoutedEventArgs e)
    {
        AiText.Text = "Consultando Gemini...";
        try
        {
            var result = await _gemini.AnalyzeAsync(SmartSummary.Text + "\n\n" + string.Join("\n", SmartList.Items.OfType<FrameworkElement>().Select(x => x.ToString())));
            AiText.Text = result;
        }
        catch (Exception ex) { AiText.Text = $"IA indisponível: {ex.Message}"; }
    }

    private void SaveGeminiKey_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var key = GeminiKeyBox.Password.Trim();
            if (string.IsNullOrWhiteSpace(key)) { GeminiSettingsText.Text = "Digite uma chave antes de salvar."; return; }
            GeminiSettingsStore.Save(key);
            _gemini = new GeminiDiagnosticClient(apiKey: key);
            GeminiSettingsText.Text = "Chave salva protegida pelo Windows. A IA está pronta para uso.";
            GeminiKeyBox.Clear();
        }
        catch (Exception ex) { GeminiSettingsText.Text = $"Não foi possível salvar a chave: {ex.Message}"; }
    }

    private void ClearGeminiKey_Click(object sender, RoutedEventArgs e)
    {
        GeminiSettingsStore.Clear();
        _gemini = new GeminiDiagnosticClient();
        GeminiSettingsText.Text = "Chave removida deste computador.";
    }

    private void ApplyTheme_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            SetBrush("Bg", ThemeBgBox.Text, false); SetBrush("Sidebar", ThemeSidebarBox.Text, false); SetBrush("Accent", ThemeAccentBox.Text, false); SetBrush("Neon", ThemeNeonBox.Text, false);
            var glass = GlassModeBox.IsChecked == true;
            SetBrush("Panel", ThemePanelBox.Text, glass); SetBrush("PanelRaised", ThemePanelBox.Text, glass);
            ThemeStatusText.Text = glass ? "Tema Liquid Glass aplicado." : "Tema personalizado aplicado.";
        }
        catch (Exception ex) { ThemeStatusText.Text = $"Cor inválida. Use #RRGGBB ou #AARRGGBB: {ex.Message}"; }
    }

    private static void SetBrush(string key, string text, bool glass)
    {
        var color = (Color)ColorConverter.ConvertFromString(text.Trim());
        if (glass && (key is "Panel" or "PanelRaised")) color.A = 205;
        if (Application.Current.Resources[key] is SolidColorBrush brush) brush.Color = color;
        else Application.Current.Resources[key] = new SolidColorBrush(color);
    }

    private static void OpenTaskManager()
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("taskmgr.exe") { UseShellExecute = true }); }
        catch { }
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
                GameList.Items.Add(game);
                var row = new DockPanel { Margin = new Thickness(0, 8, 0, 8), LastChildFill = true };
                var icon = ExtractExecutableIcon(game.ExecutablePath);
                if (icon is not null) row.Children.Add(new Image { Source = icon, Width = 42, Height = 42, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top });
                row.Children.Add(new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
                LibraryList.Items.Add(row);
            }
            if (all.Length == 0) LibraryList.Items.Add(new TextBlock { Text = "Nenhum jogo detectado. Use 'Adicionar executável' para cadastrar um jogo manualmente.", Foreground = (System.Windows.Media.Brush)FindResource("Muted"), Margin = new Thickness(0, 8, 0, 8), TextWrapping = TextWrapping.Wrap });
        }
        catch (Exception ex) { GameStatus.Text = $"A detecção não pôde ser concluída: {ex.Message}"; }
    }

    private static ImageSource? ExtractExecutableIcon(string? executablePath)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath)) return null;
        try
        {
            using var icon = DrawingIcon.ExtractAssociatedIcon(executablePath);
            if (icon is null) return null;
            var source = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(42, 42));
            source.Freeze();
            return source;
        }
        catch { return null; }
    }

    private void AddGame_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Executáveis (*.exe)|*.exe", CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) != true) return;
        var found = _gameOptimizer.DetectManualExecutables(new[] { dialog.FileName }).FirstOrDefault();
        if (found is null) { GameStatus.Text = "O executável selecionado não está disponível."; return; }
        GameList.Items.Add(found);
        GameList.SelectedItem = found;
        GameStatus.Text = $"Executável manual adicionado: {found.ExecutablePath}";
    }

    private void GameList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selectedGame = GameList.SelectedItem as GameCandidate;
        if (_selectedGame is null) return;
        var profile = _profiles.Load(_selectedGame.Id);
        ProfileNameBox.Text = profile?.DisplayName ?? _selectedGame.Name;
        PreferPriorityBox.IsChecked = profile?.PreferHighPriority ?? false;
        PriorityCombo.SelectedIndex = (int)(profile?.Priority ?? GamePriorityMode.AboveNormal);
        SelectedGameText.Text = $"{_selectedGame.Name}\nOrigem: {_selectedGame.Source}\nExecutável: {_selectedGame.ExecutablePath ?? "indisponível"}\nProcesso: {_selectedGame.ProcessId?.ToString() ?? "não iniciado"}";
    }

    private GameProfile? ReadProfileFromForm()
    {
        if (_selectedGame is null) return null;
        var priority = PriorityCombo.SelectedItem is ComboBoxItem item && Enum.TryParse<GamePriorityMode>(item.Content?.ToString(), true, out var parsed) ? parsed : GamePriorityMode.AboveNormal;
        if (priority == GamePriorityMode.High && MessageBox.Show("High pode prejudicar outros processos. Usar somente com justificativa?", "Confirmação de risco", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return null;
        return new GameProfile(_selectedGame.Id, string.IsNullOrWhiteSpace(ProfileNameBox.Text) ? _selectedGame.Name : ProfileNameBox.Text.Trim(), PreferPriorityBox.IsChecked == true, false, 0, priority);
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        var profile = ReadProfileFromForm();
        if (profile is null) { GameStatus.Text = "Selecione um jogo e confirme o perfil."; return; }
        _profiles.Save(profile);
        GameStatus.Text = $"Perfil salvo para {profile.DisplayName}. Nenhuma alteração foi aplicada.";
    }

    private void ApplyGameNow_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame is null || !_selectedGame.IsRunning || !_selectedGame.ProcessId.HasValue)
        {
            GameStatus.Text = "Selecione um jogo que esteja em execução. Use 'Escanear jogos' para atualizar a lista.";
            return;
        }
        var profile = ReadProfileFromForm();
        if (profile is null) return;
        if (MessageBox.Show($"Aplicar prioridade {profile.Priority} temporariamente em {profile.DisplayName}? A prioridade será restaurada pelo histórico.", "Confirmar otimização do jogo", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            var session = _gameOptimizer.ApplyTemporary(_selectedGame, profile, true);
            GameStatus.Text = session.Changed ? $"Prioridade aplicada ao processo {session.Game.Name}. Restaure pelo histórico após terminar." : "Nenhuma alteração foi aplicada; confirme que a prioridade temporária está habilitada.";
            RefreshHistory();
        }
        catch (Exception ex) { GameStatus.Text = $"Falha ao aplicar prioridade: {ex.Message}"; }
    }

    private async void StartGame_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame is null || string.IsNullOrWhiteSpace(_selectedGame.ExecutablePath)) { GameStatus.Text = "Selecione um jogo com executável disponível."; return; }
        var profile = ReadProfileFromForm();
        if (profile is null) return;
        _profiles.Save(profile);
        if (MessageBox.Show($"Iniciar {profile.DisplayName} e aplicar somente o perfil confirmado?", "Iniciar e otimizar", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        try
        {
            _activeLaunch = _gameOptimizer.LaunchAndOptimize(_selectedGame, profile, true);
            GameStatus.Text = $"Sessão {_activeLaunch.Session.Id} ativa. Processo {_activeLaunch.Process.Id}; prioridade temporária: {profile.Priority}. Aguardando encerramento para restaurar.";
            await MonitorLaunchAsync(_activeLaunch);
        }
        catch (Exception ex) { GameStatus.Text = $"Falha ao iniciar ou aplicar o perfil: {ex.Message}"; }
    }

    private async Task MonitorLaunchAsync(GameLaunchResult launch)
    {
        try
        {
            var result = await _gameOptimizer.MonitorAndRestoreAsync(launch);
            await Dispatcher.InvokeAsync(() => { GameStatus.Text = $"Sessão finalizada: {result.Message}"; RefreshHistory(); });
        }
        catch (OperationCanceledException) { GameStatus.Text = "Monitoramento cancelado; a sessão pode ser restaurada pelo histórico."; }
        finally { if (ReferenceEquals(_activeLaunch, launch)) _activeLaunch = null; }
    }

    private void RefreshHistory_Click(object sender, RoutedEventArgs e) => RefreshHistory();

    private void RefreshHistory()
    {
        HistoryList.Items.Clear();
        RecentActivityList.Items.Clear();
        if (_journal.Records.Count == 0)
        {
            var empty = new TextBlock { Text = "Nenhuma atividade registrada ainda.", Foreground = (System.Windows.Media.Brush)FindResource("Muted"), Margin = new Thickness(0, 8, 0, 8) };
            HistoryList.Items.Add(empty);
            RecentActivityList.Items.Add(new TextBlock { Text = "Nenhuma atividade recente.", Foreground = (System.Windows.Media.Brush)FindResource("Muted"), Margin = new Thickness(0, 8, 0, 8) });
            return;
        }
        foreach (var record in _journal.Records.OrderByDescending(x => x.Timestamp))
        {
            var panel = new StackPanel { Margin = new Thickness(0, 8, 0, 8) };
            panel.Children.Add(new TextBlock { Text = $"{record.Timestamp.ToLocalTime():G} | {record.Module} | {record.Description}\nAntes: {record.Before} | Depois: {record.After}\nRestaurável: {(record.Reversible ? "sim" : "não")} | ID: {record.Id}", TextWrapping = TextWrapping.Wrap });
            if (record.Reversible)
            {
                var restoreButton = new Button { Content = "RESTAURAR ESTA ALTERAÇÃO", Tag = record, Padding = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 5, 0, 0) };
                restoreButton.Click += RestoreRecord_Click;
                panel.Children.Add(restoreButton);
            }
            HistoryList.Items.Add(panel);
            if (RecentActivityList.Items.Count < 4) RecentActivityList.Items.Add(new TextBlock { Text = $"{record.Description}\n{record.Timestamp.ToLocalTime():g} · {(record.Reversible ? "restaurável" : "sem restauração registrada")}", Margin = new Thickness(0, 7, 0, 7), TextWrapping = TextWrapping.Wrap });
        }
    }

    private void RestoreRecord_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ChangeRecord record }) return;
        if (MessageBox.Show($"Restaurar '{record.Description}'? O estado atual será verificado pelo módulo.", "Confirmar restauração", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            var result = record.Module.Equals(GameOptimizer.ModuleName, StringComparison.OrdinalIgnoreCase)
                ? _gameOptimizer.Restoration.Restore(record.Id)
                : record.Module.Equals("Performance", StringComparison.OrdinalIgnoreCase)
                    ? new RestorationResult(record.Id, _windowsTweakExecutor.Restore(record), "Restauração do ajuste de performance concluída.")
                    : record.Module.Equals("Gaming", StringComparison.OrdinalIgnoreCase) || record.Module.Equals("Privacy", StringComparison.OrdinalIgnoreCase)
                        ? new RestorationResult(record.Id, _windowsTweakExecutor.Restore(record), "Restauração do ajuste concluída.")
                : new RestorationResult(record.Id, false, "Nenhum restaurador real está registrado para este módulo.");
        GameStatus.Text = result.Message;
        RefreshHistory();
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && int.TryParse(button.Tag?.ToString(), out var index) && index >= 0 && index < MainTabs.Items.Count) MainTabs.SelectedIndex = index;
    }

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_activeLaunch is null || _activeLaunch.Process.HasExited || string.IsNullOrWhiteSpace(_activeLaunch.Session.Id)) return;
        if (MessageBox.Show("Existe uma sessão ativa. Restaurar a prioridade antes de fechar?", "Sessão ativa", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes) _gameOptimizer.Restore(_activeLaunch.Session.Id);
    }
}

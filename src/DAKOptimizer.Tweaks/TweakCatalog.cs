using Microsoft.Win32;
using DAKOptimizer.Core;

namespace DAKOptimizer.Tweaks;

public enum TweakCapability { ReadOnly, ExecutorAvailable, Partial, Planned }

public sealed record TweakAssessment(TweakDefinition Definition, bool Supported, string CurrentState, string Detection, bool CanApply)
{
    public TweakCapability Capability => CanApply
        ? TweakCapability.ExecutorAvailable
        : Definition.Id is "gaming.boost-temporary" or "privacy.telemetry-diagnosis" or "services.inventory" or "apps.appx-inventory"
            ? TweakCapability.Partial
            : Definition.Id.StartsWith("diagnostics.", StringComparison.OrdinalIgnoreCase)
              || Definition.Id.StartsWith("security.", StringComparison.OrdinalIgnoreCase)
              || Definition.Id is "startup.inventory" or "startup.scheduled-tasks" or "network.adapters" or "network.connectivity"
                ? TweakCapability.ReadOnly
                : TweakCapability.Planned;
}

/// <summary>Catálogo declarativo de ajustes. Cada item é auditável; só itens com executor seguro são marcados como aplicáveis.</summary>
public sealed class TweakCatalog
{
    public IReadOnlyList<TweakDefinition> All { get; } = Base().Concat(Extended()).ToArray();

    public IReadOnlyList<TweakAssessment> AssessAll(RegistryTweakEngine? registry = null) => All.Select(x => Assess(x, registry)).ToArray();

    private static TweakDefinition T(string id, string name, string description, string category, RiskLevel risk, bool reversible = false) => new(id, name, description, category, risk, reversible);

    private static IEnumerable<TweakDefinition> Base() => new[]
    {
        T("performance.game-mode", "Game Mode", "Consulta a configuração do Game Mode; aplicação depende do executor Windows validado.", "Performance", RiskLevel.Safe),
        T("performance.transparency", "Transparência", "Altera a preferência visual do usuário e permite restauração pelo histórico.", "Performance", RiskLevel.Caution, true),
        T("network.dns-cache", "Cache DNS", "Executa ipconfig /flushdns somente após confirmação explícita.", "Network", RiskLevel.Caution),
        T("storage.temp-files", "Arquivos temporários", "Identifica temporários antes de qualquer remoção.", "Storage", RiskLevel.Safe),
        T("startup.inventory", "Inventário de inicialização", "Lista entradas de inicialização sem alterá-las.", "Startup", RiskLevel.Safe),
        T("security.tpm-readonly", "Diagnóstico TPM", "Consulta somente leitura do TPM quando disponível.", "Security", RiskLevel.Safe),
        T("security.secure-boot", "Diagnóstico Secure Boot", "Consulta o estado do Secure Boot.", "Security", RiskLevel.Safe),
        T("startup.scheduled-tasks", "Tarefas agendadas", "Lista tarefas e seus estados sem desativá-las.", "Startup", RiskLevel.Safe),
        T("system.windows-details", "Detalhes do Windows", "Consulta edição, build, arquitetura e instalação.", "Windows", RiskLevel.Safe),
        T("diagnostics.process-memory", "Processos por memória", "Ordena processos pelo working set para investigar consumo.", "Diagnostics", RiskLevel.Safe),
        T("diagnostics.storage-space", "Espaço das unidades", "Consulta espaço total e disponível sem apagar arquivos.", "Storage", RiskLevel.Safe),
        T("apps.appx-inventory", "Inventário Appx/UWP", "Lista pacotes Appx e identifica componentes essenciais.", "Applications", RiskLevel.Safe),
        T("services.inventory", "Inventário de serviços", "Captura o estado atual dos serviços.", "Services", RiskLevel.Caution, true),
        T("network.adapters", "Adaptadores de rede", "Lista adaptadores, estado, endereços e velocidade.", "Network", RiskLevel.Safe),
        T("network.dns", "Servidores DNS", "Lê DNS configurado e permite troca validada.", "Network", RiskLevel.Caution, true),
        T("network.connectivity", "Conectividade e latência", "Testa hosts limitados e registra latência.", "Network", RiskLevel.Safe),
        T("storage.inventory", "Inventário de temporários", "Lista arquivos em diretórios aprovados com limites.", "Storage", RiskLevel.Safe),
        T("storage.clean-confirmed", "Limpeza confirmada", "Exclui candidatos aprovados em diretórios temporários.", "Storage", RiskLevel.Caution),
        T("apps.winget-install", "Instalação via WinGet", "Valida ID exato e oferece preview antes de chamar winget.", "Applications", RiskLevel.Caution),
        T("privacy.telemetry-diagnosis", "Diagnóstico de telemetria", "Detecta controles suportados sem alterar segurança, update ou firewall.", "Privacy", RiskLevel.Caution, true),
        T("gaming.boost-temporary", "Gaming Boost temporário", "Coleta métricas e aplica somente perfis com snapshot.", "Gaming", RiskLevel.Caution, true),
        T("gaming.android-emulators", "Detecção de emuladores", "Detecta emuladores por processos e caminhos sem tocar nos jogos.", "Gaming", RiskLevel.Safe)
    };

    private static IEnumerable<TweakDefinition> Extended() => new[]
    {
        T("performance.power-plan", "Plano de energia atual", "Identifica o plano ativo e registra a fonte da informação.", "Performance", RiskLevel.Safe),
        T("performance.cpu-topology", "Topologia da CPU", "Consulta núcleos, threads e fabricante antes de recomendar ajustes.", "Performance", RiskLevel.Safe),
        T("performance.timer-resolution", "Resolução do temporizador", "Audita a resolução atual; não força timer global sem confirmação.", "Performance", RiskLevel.Caution),
        T("performance.background-apps", "Aplicativos em segundo plano", "Lista processos concorrentes para análise contextual.", "Performance", RiskLevel.Safe),
        T("performance.visual-effects", "Efeitos visuais", "Identifica preferências visuais do usuário sem aplicar preset cego.", "Performance", RiskLevel.Caution),
        T("performance.animations", "Animações do Windows", "Lê preferências de animação para diagnóstico de responsividade.", "Performance", RiskLevel.Safe),
        T("performance.font-smoothing", "Suavização de fontes", "Lê a preferência de suavização sem alterá-la automaticamente.", "Performance", RiskLevel.Safe),
        T("performance.fullscreen-optimizations", "Otimizações de tela cheia", "Audita compatibilidade por executável, sem sobrescrever perfis de jogos.", "Performance", RiskLevel.Caution),
        T("performance.hpet-status", "Estado do HPET", "Registra configuração disponível; não executa bcdedit automaticamente.", "Performance", RiskLevel.Danger),
        T("performance.core-parking", "Core parking", "Identifica políticas do sistema sem forçar desativação de núcleos.", "Performance", RiskLevel.Caution),
        T("performance.memory-compression", "Compressão de memória", "Consulta o estado do recurso antes de qualquer decisão.", "Performance", RiskLevel.Safe),
        T("performance.pagefile", "Arquivo de paginação", "Audita configuração e espaço; não redimensiona sem validação.", "Performance", RiskLevel.Caution),
        T("performance.prefetch", "Prefetch/SysMain", "Verifica serviço e configuração, preservando o padrão do Windows.", "Performance", RiskLevel.Caution),
        T("performance.game-bar", "Game Bar", "Audita estado e impacto potencial por perfil do usuário.", "Gaming", RiskLevel.Safe),
        T("performance.capture-overlays", "Captura e overlays", "Identifica componentes de captura ativos antes de jogar.", "Gaming", RiskLevel.Safe),
        T("privacy.ad-id", "ID de publicidade", "Identifica a preferência de publicidade do usuário; alteração exige executor dedicado.", "Privacy", RiskLevel.Caution),
        T("privacy.activity-history", "Histórico de atividades", "Audita políticas de histórico sem apagar dados automaticamente.", "Privacy", RiskLevel.Caution),
        T("privacy.location", "Localização", "Mostra disponibilidade da política de localização sem alterar permissões.", "Privacy", RiskLevel.Caution),
        T("privacy.camera", "Permissões de câmera", "Lista permissões configuradas sem revogar acesso de aplicativos.", "Privacy", RiskLevel.Caution),
        T("privacy.microphone", "Permissões de microfone", "Lista permissões configuradas sem revogar acesso de aplicativos.", "Privacy", RiskLevel.Caution),
        T("privacy.diagnostics", "Dados de diagnóstico", "Audita nível configurado e documenta impacto da alteração.", "Privacy", RiskLevel.Caution),
        T("privacy.cloud-content", "Conteúdo sugerido", "Verifica controles de conteúdo sugerido do Windows.", "Privacy", RiskLevel.Safe),
        T("privacy.feedback", "Solicitações de feedback", "Identifica frequência de feedback sem alterar políticas.", "Privacy", RiskLevel.Safe),
        T("privacy.tailored-experiences", "Experiências personalizadas", "Audita personalização baseada em diagnóstico.", "Privacy", RiskLevel.Caution),
        T("privacy.smart-screen", "SmartScreen", "Somente consulta; nunca desativa proteção automaticamente.", "Privacy", RiskLevel.Safe),
        T("network.tcp-autotuning", "TCP autotuning", "Audita o nível TCP atual sem executar netsh irreversível.", "Network", RiskLevel.Caution),
        T("network.ecn", "ECN", "Consulta ECN e registra compatibilidade de rede.", "Network", RiskLevel.Caution),
        T("network.rss", "Receive-side scaling", "Audita RSS do adaptador antes de recomendar mudança.", "Network", RiskLevel.Safe),
        T("network.offloads", "Offloads da placa", "Lista capacidades de offload sem aplicar preset universal.", "Network", RiskLevel.Caution),
        T("network.mtu", "MTU", "Detecta MTU e evita alterações sem teste de fragmentação.", "Network", RiskLevel.Caution),
        T("network.proxy", "Proxy do Windows", "Consulta proxy efetivo para explicar latência e bloqueios.", "Network", RiskLevel.Safe),
        T("network.wifi-profile", "Perfis Wi-Fi", "Lista metadados de perfis sem expor chaves ou modificá-los.", "Network", RiskLevel.Safe),
        T("network.firewall-profile", "Perfis do Firewall", "Consulta estado por perfil; não desativa firewall.", "Network", RiskLevel.Safe),
        T("network.ipv6", "IPv6", "Audita disponibilidade por adaptador e evita desativação genérica.", "Network", RiskLevel.Caution),
        T("network.dns-over-https", "DNS over HTTPS", "Detecta política suportada e documenta compatibilidade.", "Network", RiskLevel.Caution),
        T("storage.recycle-bin", "Lixeira", "Calcula espaço ocupado e oferece limpeza somente confirmada.", "Storage", RiskLevel.Caution),
        T("storage.windows-update-cache", "Cache do Windows Update", "Identifica tamanho sem apagar conteúdo de atualização automaticamente.", "Storage", RiskLevel.Danger),
        T("storage.delivery-optimization", "Delivery Optimization", "Audita cache compartilhado sem interromper atualizações.", "Storage", RiskLevel.Caution),
        T("storage.thumbnail-cache", "Cache de miniaturas", "Mede cache de miniaturas antes de propor limpeza.", "Storage", RiskLevel.Safe),
        T("storage.shader-cache", "Cache de shaders", "Identifica cache de shaders por usuário; limpeza depende de confirmação.", "Storage", RiskLevel.Caution),
        T("storage.browser-cache", "Cache de navegadores", "Lista caminhos e tamanho sem apagar sessões ou credenciais.", "Storage", RiskLevel.Caution),
        T("storage.large-files", "Arquivos grandes", "Localiza candidatos por tamanho sem excluir arquivos pessoais.", "Storage", RiskLevel.Safe),
        T("storage.old-downloads", "Downloads antigos", "Lista arquivos antigos para revisão manual.", "Storage", RiskLevel.Safe),
        T("services.print-spooler", "Print Spooler", "Mostra estado e dependências; nunca desliga se houver impressora em uso.", "Services", RiskLevel.Caution),
        T("services.xbox", "Serviços Xbox", "Audita serviços Xbox e só recomenda ação se nenhum jogo os exigir.", "Services", RiskLevel.Caution),
        T("services.search", "Windows Search", "Mede estado do serviço antes de qualquer ajuste.", "Services", RiskLevel.Caution),
        T("services.sysmain", "SysMain", "Audita SysMain correlacionando com memória e armazenamento.", "Services", RiskLevel.Caution),
        T("services.telemetry", "Serviços de diagnóstico", "Identifica serviços relacionados sem desativar telemetria às cegas.", "Services", RiskLevel.Danger),
        T("services.bluetooth", "Bluetooth", "Verifica dependências antes de sugerir qualquer mudança.", "Services", RiskLevel.Caution),
        T("services.remote-registry", "Remote Registry", "Audita estado e política; qualquer mudança exige confirmação administrativa.", "Services", RiskLevel.Danger),
        T("services.bits", "BITS", "Preserva BITS quando há atualizações ou downloads em andamento.", "Services", RiskLevel.Caution),
        T("startup.task-impact", "Impacto de inicialização", "Classifica entradas conhecidas por impacto sem desabilitar itens.", "Startup", RiskLevel.Safe),
        T("startup.run-current-user", "Inicialização do usuário", "Lista entradas HKCU e informa caminho da origem.", "Startup", RiskLevel.Safe),
        T("startup.run-local-machine", "Inicialização do computador", "Lista entradas HKLM sem editar o registro.", "Startup", RiskLevel.Safe),
        T("startup.scheduled-enabled", "Tarefas habilitadas", "Filtra tarefas habilitadas e preserva o inventário completo.", "Startup", RiskLevel.Safe),
        T("startup.scheduled-non-microsoft", "Tarefas de terceiros", "Identifica tarefas de terceiros para revisão individual.", "Startup", RiskLevel.Caution),
        T("startup.services-auto", "Serviços automáticos", "Lista serviços automáticos e dependências críticas.", "Services", RiskLevel.Safe),
        T("startup.boot-duration", "Duração de boot", "Consulta eventos disponíveis e não inventa tempos ausentes.", "Startup", RiskLevel.Safe),
        T("startup.autoruns-audit", "Auditoria de autoruns", "Consolida fontes de inicialização suportadas pelo Windows.", "Startup", RiskLevel.Safe),
        T("gaming.gpu-detection", "GPU e driver", "Identifica GPU, driver e memória quando o Windows fornece os dados.", "Gaming", RiskLevel.Safe),
        T("gaming.vram-detection", "VRAM", "Exibe VRAM somente quando reportada pelo driver.", "Gaming", RiskLevel.Safe),
        T("gaming.process-priority", "Prioridade do processo", "Aplica Normal/AboveNormal/High somente em sessão confirmada e restaurável.", "Gaming", RiskLevel.Caution, true),
        T("gaming.session-restore", "Restauração da sessão", "Registra valor anterior, novo valor, processo e horário.", "Gaming", RiskLevel.Caution, true),
        T("gaming.emulator-profile", "Perfis de emulador", "Detecta processos de emuladores e permite perfil separado.", "Gaming", RiskLevel.Safe),
        T("gaming.overlay-audit", "Auditoria de overlays", "Lista sobreposições conhecidas sem encerrar processos.", "Gaming", RiskLevel.Safe),
        T("gaming.fps-source", "Fonte de FPS", "Separa FPS nativo de dados indisponíveis; não simula métricas.", "Gaming", RiskLevel.Safe),
        T("gaming.frametime-source", "Fonte de frametime", "Mostra frametime somente com fonte confiável disponível.", "Gaming", RiskLevel.Safe),
        T("gaming.session-history", "Histórico de sessões", "Persiste sessões e alterações para auditoria posterior.", "Gaming", RiskLevel.Safe),
        T("gaming.launch-profile", "Iniciar e otimizar", "Inicia executável fornecido, captura processo e monitora encerramento.", "Gaming", RiskLevel.Caution, true),
        T("diagnostics.cpu-load", "Carga de CPU", "Coleta carga atual sem projetar desempenho futuro.", "Diagnostics", RiskLevel.Safe),
        T("diagnostics.ram-pressure", "Pressão de RAM", "Classifica pressão usando memória disponível e processos reais.", "Diagnostics", RiskLevel.Safe),
        T("diagnostics.temperature", "Temperaturas", "Exibe sensores somente quando WMI/driver fornece valor confiável.", "Diagnostics", RiskLevel.Safe),
        T("diagnostics.disk-io", "I/O de disco", "Coleta leitura e escrita reportadas pelo Windows.", "Diagnostics", RiskLevel.Safe),
        T("diagnostics.process-tree", "Árvore de processos", "Inspeciona processos acessíveis sem manipular memória.", "Diagnostics", RiskLevel.Safe),
        T("security.defender-status", "Estado do Defender", "Consulta proteção e exclusões sem alterar segurança.", "Security", RiskLevel.Safe),
        T("security.firewall-status", "Estado do Firewall", "Consulta perfis e regras relevantes sem desativação.", "Security", RiskLevel.Safe),
        T("security.update-status", "Estado do Windows Update", "Consulta serviço e pendências antes de recomendar ação.", "Security", RiskLevel.Safe),
        T("security.driver-signing", "Assinatura de drivers", "Audita política de assinatura sem modificar boot configuration.", "Security", RiskLevel.Caution),
        T("security.device-encryption", "Criptografia do dispositivo", "Consulta estado de proteção sem tocar nas chaves.", "Security", RiskLevel.Safe)
    };

    private static TweakAssessment Assess(TweakDefinition definition, RegistryTweakEngine? registry)
    {
        if (definition.Id == "performance.transparency" && registry is not null)
        {
            var state = registry.ReadTransparency();
            return new(definition, OperatingSystem.IsWindows(), state.Exists ? $"configurado: {state.Value}" : "não configurado", "Registro HKCU disponível para leitura", OperatingSystem.IsWindows());
        }
        if (definition.Id is "performance.game-mode" or "privacy.ad-id" or "performance.animations" or "performance.background-apps" or "performance.game-bar" or "gaming.capture-overlays" or "privacy.activity-history" or "privacy.feedback" or "privacy.tailored-experiences" or "privacy.cloud-content")
            return new(definition, OperatingSystem.IsWindows(), "preferência HKCU detectável", "executor Windows mapeado, com backup e restauração condicionada", OperatingSystem.IsWindows());
        if (definition.Id is "gaming.process-priority" or "gaming.launch-profile")
            return new(definition, OperatingSystem.IsWindows(), "executor disponível na sessão Game Optimizer", "prioridade/processo são capturados antes da alteração", OperatingSystem.IsWindows());
        if (definition.Id == "gaming.launch-profile")
            return new(definition, OperatingSystem.IsWindows(), "executor disponível sob confirmação", "processo é monitorado até o encerramento", OperatingSystem.IsWindows());
        if (definition.Id is "security.tpm-readonly" or "security.secure-boot")
            return new(definition, OperatingSystem.IsWindows(), "consulte o diagnóstico de segurança", "módulo Windows disponível para consulta", false);
        if (definition.Id == "network.dns-cache")
            return new(definition, OperatingSystem.IsWindows(), "limpeza sob confirmação", "NetworkOptimizer usa ipconfig /flushdns", OperatingSystem.IsWindows());
        if (definition.Id == "network.dns")
            return new(definition, OperatingSystem.IsWindows(), "diagnóstico sob demanda", "NetworkOptimizer fornece inventário/execução validada", OperatingSystem.IsWindows());
        if (definition.Id is "storage.inventory" or "storage.clean-confirmed")
            return new(definition, true, "inventário sob demanda", "StorageCleaner limita diretórios e exige confirmação", false);
        if (definition.Id == "privacy.telemetry-diagnosis")
            return new(definition, OperatingSystem.IsWindows(), "diagnóstico sob demanda", "backend detecta suporte e risco", OperatingSystem.IsWindows());
        if (definition.Id == "gaming.boost-temporary")
            return new(definition, OperatingSystem.IsWindows(), "coleta e perfil temporário", "exige snapshot para restauração", OperatingSystem.IsWindows());
        if (definition.Id == "gaming.android-emulators")
            return new(definition, true, "detecção sob demanda", "somente processos/caminhos", false);
        var supported = OperatingSystem.IsWindows();
        return new(definition, supported, "diagnóstico sob demanda", supported ? "item catalogado; executor específico ainda não conectado" : "requer Windows", false);
    }
}

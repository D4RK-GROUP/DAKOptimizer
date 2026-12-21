using Microsoft.Win32;
using DAKOptimizer.Core;

namespace DAKOptimizer.Tweaks;

public sealed record TweakAssessment(TweakDefinition Definition, bool Supported, string CurrentState, string Detection, bool CanApply);

public sealed class TweakCatalog
{
    public IReadOnlyList<TweakDefinition> All { get; } = new[]
    {
        new TweakDefinition("performance.game-mode", "Game Mode", "Consulta a configuração do Game Mode; nenhuma alteração é feita por este catálogo.", "Performance", RiskLevel.Safe, false),
        new TweakDefinition("performance.transparency", "Transparência", "Altera a preferência visual do usuário e permite restauração pelo histórico.", "Performance", RiskLevel.Caution, true),
        new TweakDefinition("network.dns-cache", "Cache DNS", "Executa ipconfig /flushdns somente após confirmação explícita; não altera servidores configurados.", "Network", RiskLevel.Caution, false),
        new TweakDefinition("storage.temp-files", "Arquivos temporários", "Identifica temporários antes de qualquer remoção; nenhuma exclusão automática.", "Storage", RiskLevel.Safe, false),
        new TweakDefinition("startup.inventory", "Inventário de inicialização", "Lista entradas de inicialização sem alterá-las.", "Startup", RiskLevel.Safe, false),
        new TweakDefinition("security.tpm-readonly", "Diagnóstico TPM", "Consulta somente leitura do TPM quando disponível.", "Security", RiskLevel.Safe, false),
        new TweakDefinition("security.secure-boot", "Diagnóstico Secure Boot", "Consulta o estado do Secure Boot.", "Security", RiskLevel.Safe, false),
        new TweakDefinition("startup.scheduled-tasks", "Inventário de tarefas agendadas", "Lista tarefas sem desativá-las.", "Startup", RiskLevel.Safe, false),
        new TweakDefinition("system.windows-details", "Detalhes do Windows", "Consulta edição, build, arquitetura e instalação.", "Windows", RiskLevel.Safe, false),
        new TweakDefinition("diagnostics.process-memory", "Processos por memória", "Ordena processos pelo working set para investigar consumo.", "Diagnostics", RiskLevel.Safe, false),
        new TweakDefinition("diagnostics.storage-space", "Espaço das unidades", "Consulta espaço total e disponível sem apagar arquivos.", "Storage", RiskLevel.Safe, false),
        new TweakDefinition("apps.appx-inventory", "Inventário Appx/UWP", "Lista pacotes Appx instalados e identifica componentes essenciais; não remove pacotes.", "Applications", RiskLevel.Safe, false),
        new TweakDefinition("services.inventory", "Inventário de serviços", "Captura o estado atual de serviços; alterações exigem confirmação e preservam snapshot para restauração.", "Services", RiskLevel.Caution, true),
        new TweakDefinition("network.adapters", "Adaptadores de rede", "Lista adaptadores, estado, tipo, endereços e velocidade; somente leitura.", "Network", RiskLevel.Safe, false),
        new TweakDefinition("network.dns", "Servidores DNS", "Lê DNS configurado e permite troca validada somente após confirmação explícita.", "Network", RiskLevel.Caution, true),
        new TweakDefinition("network.connectivity", "Conectividade e latência", "Testa hosts limitados por ICMP e registra latência; não altera a rede.", "Network", RiskLevel.Safe, false),
        new TweakDefinition("storage.inventory", "Inventário de temporários", "Lista arquivos temporários em diretórios aprovados com limite de itens/tamanho; não exclui durante a coleta.", "Storage", RiskLevel.Safe, false),
        new TweakDefinition("storage.clean-confirmed", "Limpeza confirmada", "Exclui somente candidatos do inventário em diretórios temporários aprovados, após confirmação explícita.", "Storage", RiskLevel.Caution, false),
        new TweakDefinition("apps.winget-install", "Instalação via winget", "Valida ID exato e oferece pré-visualização; instalação requer confirmação explícita e usa winget.", "Applications", RiskLevel.Caution, false)
        ,new TweakDefinition("privacy.telemetry-diagnosis", "Diagnóstico de telemetria", "Detecta controles suportados do Windows e seu risco; não altera Defender, Firewall, Windows Update, TPM ou Secure Boot.", "Privacy", RiskLevel.Caution, true)
        ,new TweakDefinition("gaming.boost-temporary", "Gaming Boost temporário", "Coleta processos, energia e métricas de CPU/RAM/GPU; perfil temporário exige confirmação e restauração.", "Gaming", RiskLevel.Caution, true)
        ,new TweakDefinition("gaming.android-emulators", "Detecção de emuladores", "Detecta BlueStacks, LDPlayer e MEmu por processos/caminhos sem modificar arquivos de jogos.", "Gaming", RiskLevel.Safe, false)
    };

    public IReadOnlyList<TweakAssessment> AssessAll(RegistryTweakEngine? registry = null) => All.Select(x => Assess(x, registry)).ToArray();

    private static TweakAssessment Assess(TweakDefinition definition, RegistryTweakEngine? registry)
    {
        if (definition.Id == "performance.transparency" && registry is not null)
        {
            var state = registry.ReadTransparency();
            return new(definition, OperatingSystem.IsWindows(), state.Exists ? $"configurado: {state.Value}" : "não configurado", "Registro HKCU disponível para leitura", OperatingSystem.IsWindows());
        }
        if (definition.Id is "security.tpm-readonly" or "security.secure-boot")
            return new(definition, OperatingSystem.IsWindows(), "consulte o diagnóstico de segurança", "módulo Windows disponível para consulta", false);
        if (definition.Id == "performance.game-mode")
            return new(definition, OperatingSystem.IsWindows(), "somente leitura", "não há executor de alteração neste módulo", false);
        if (definition.Id == "apps.appx-inventory")
            return new(definition, OperatingSystem.IsWindows(), "inventário sob demanda", "módulo Appx disponível para inventário; remoção não é executada pelo catálogo", false);
        if (definition.Id == "services.inventory")
            return new(definition, OperatingSystem.IsWindows(), "captura sob demanda", "alterações exigem confirmação e snapshot; não há alteração automática", false);
        if (definition.Id is "network.adapters" or "network.dns" or "network.connectivity")
            return new(definition, OperatingSystem.IsWindows(), "diagnóstico sob demanda", "NetworkOptimizer fornece inventário/execução validada", definition.Id == "network.dns" && OperatingSystem.IsWindows());
        if (definition.Id == "network.dns-cache")
            return new(definition, OperatingSystem.IsWindows(), "limpeza sob confirmação", "NetworkOptimizer.FlushDns usa ipconfig /flushdns", OperatingSystem.IsWindows());
        if (definition.Id is "storage.inventory" or "storage.clean-confirmed")
            return new(definition, true, "inventário sob demanda", "StorageCleaner limita diretórios, itens e exige confirmação para exclusão", false);
        if (definition.Id == "apps.winget-install")
            return new(definition, OperatingSystem.IsWindows(), "preview disponível", "AppInstaller valida ID e só chama winget fora do preview", OperatingSystem.IsWindows());
        if (definition.Id == "privacy.telemetry-diagnosis")
            return new(definition, OperatingSystem.IsWindows(), "diagnóstico sob demanda", "PrivacyTelemetryBackend detecta suporte e risco antes de qualquer alteração", OperatingSystem.IsWindows());
        if (definition.Id == "gaming.boost-temporary")
            return new(definition, OperatingSystem.IsWindows(), "coleta e perfil temporário", "GamingBoost não encerra processos e exige snapshot para restauração", OperatingSystem.IsWindows());
        if (definition.Id == "gaming.android-emulators")
            return new(definition, true, "detecção sob demanda", "somente processos/caminhos; arquivos de jogos não são tocados", false);
        return new(definition, OperatingSystem.IsWindows(), "não avaliado", definition.Reversible ? "executor disponível sob confirmação" : "somente inventário ou ainda não implementado", false);
    }
}

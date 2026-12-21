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
        new TweakDefinition("privacy.ad-id", "ID de publicidade", "Ajuste reservado: requer confirmação explícita e implementação específica por versão do Windows.", "Privacy", RiskLevel.Caution, false),
        new TweakDefinition("network.dns-cache", "Cache DNS", "Limpeza explícita mediante confirmação; não é executada automaticamente.", "Network", RiskLevel.Caution, false),
        new TweakDefinition("storage.temp-files", "Arquivos temporários", "Identifica temporários antes de qualquer remoção; nenhuma exclusão automática.", "Storage", RiskLevel.Safe, false),
        new TweakDefinition("startup.inventory", "Inventário de inicialização", "Lista entradas de inicialização sem alterá-las.", "Startup", RiskLevel.Safe, false),
        new TweakDefinition("security.tpm-readonly", "Diagnóstico TPM", "Consulta somente leitura do TPM quando disponível.", "Security", RiskLevel.Safe, false),
        new TweakDefinition("security.secure-boot", "Diagnóstico Secure Boot", "Consulta o estado do Secure Boot.", "Security", RiskLevel.Safe, false),
        new TweakDefinition("apps.appx-inventory", "Inventário Appx/UWP", "Lista pacotes Appx instalados e identifica componentes essenciais; não remove pacotes.", "Applications", RiskLevel.Safe, false),
        new TweakDefinition("services.inventory", "Inventário de serviços", "Captura o estado atual de serviços; alterações exigem confirmação e preservam snapshot para restauração.", "Services", RiskLevel.Caution, true)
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
        return new(definition, OperatingSystem.IsWindows(), "não avaliado", definition.Reversible ? "executor disponível sob confirmação" : "somente inventário ou ainda não implementado", false);
    }
}

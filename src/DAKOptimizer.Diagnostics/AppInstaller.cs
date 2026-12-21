using System.Text.RegularExpressions;
using DAKOptimizer.Core;

namespace DAKOptimizer.Diagnostics;

public sealed class AppInstaller
{
    private static readonly Regex PackageId = new("^[A-Za-z0-9][A-Za-z0-9._-]{1,127}$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly IWindowsCommandRunner _runner;
    public AppInstaller(IWindowsCommandRunner? runner = null) => _runner = runner ?? new ProcessCommandRunner();

    public InstallerPreview Preview(string packageId)
    {
        if (!IsValidPackageId(packageId)) return new(packageId, string.Empty, false, "ID winget inválido; use apenas o identificador exato do pacote.");
        return new(packageId, BuildArguments(packageId), true, "Pré-visualização: nenhum processo winget foi iniciado.");
    }

    public InstallerResult Install(string packageId, bool explicitConfirmation, bool preview = true)
    {
        var check = Preview(packageId);
        if (!check.Valid) return new(packageId, explicitConfirmation, preview, false, check.Message);
        if (preview) return new(packageId, explicitConfirmation, true, false, check.Message);
        if (!explicitConfirmation) return new(packageId, false, false, false, "Confirmação explícita obrigatória para instalar.");
        if (!OperatingSystem.IsWindows() && _runner is ProcessCommandRunner) return new(packageId, true, false, false, "winget está disponível somente no Windows.");
        var result = _runner.Run("winget.exe", BuildArguments(packageId));
        return new(packageId, true, false, result.ExitCode == 0, result.ExitCode == 0 ? "Pacote instalado." : (string.IsNullOrWhiteSpace(result.StandardError) ? $"winget terminou com código {result.ExitCode}." : result.StandardError.Trim()));
    }

    public static bool IsValidPackageId(string? packageId) => packageId is not null && PackageId.IsMatch(packageId.Trim()) && !packageId.Contains(' ');
    private static string BuildArguments(string id) => $"install --id {id.Trim()} --exact --accept-source-agreements --accept-package-agreements";
}

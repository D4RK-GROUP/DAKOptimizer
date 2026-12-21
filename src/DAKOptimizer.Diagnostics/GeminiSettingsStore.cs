using System.Security.Cryptography;
using System.Text;

namespace DAKOptimizer.Diagnostics;

public static class GeminiSettingsStore
{
    private static string Path => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DAKOptimizer", "gemini.key");

    public static string? Load()
    {
        try
        {
            if (!File.Exists(Path)) return null;
            var protectedBytes = Convert.FromBase64String(File.ReadAllText(Path));
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser));
        }
        catch { return null; }
    }

    public static void Save(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A chave Gemini não pode estar vazia.", nameof(key));
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(key.Trim()), null, DataProtectionScope.CurrentUser);
        File.WriteAllText(Path, Convert.ToBase64String(protectedBytes));
    }

    public static void Clear()
    {
        if (File.Exists(Path)) File.Delete(Path);
    }
}

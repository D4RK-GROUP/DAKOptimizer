using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace DAKOptimizer.App;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            WriteCrashLog("DispatcherUnhandledException", args.Exception);
            MessageBox.Show($"O DAK Optimizer encontrou um erro, mas a falha foi registrada em:\n{LogPath}\n\n{args.Exception.Message}", "DAK Optimizer", MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => WriteCrashLog("UnhandledException", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            WriteCrashLog("UnobservedTaskException", args.Exception);
            args.SetObserved();
        };
    }

    internal static string LogPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DAKOptimizer", "startup-error.log");

    internal static void WriteCrashLog(string source, Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            var text = new StringBuilder()
                .AppendLine($"[{DateTimeOffset.Now:O}] {source}")
                .AppendLine($"OS: {Environment.OSVersion}")
                .AppendLine($"Base: {AppContext.BaseDirectory}")
                .AppendLine(exception?.ToString() ?? "Erro sem exceção detalhada")
                .AppendLine()
                .ToString();
            File.AppendAllText(LogPath, text);
        }
        catch
        {
            // O diagnóstico nunca pode impedir a abertura ou o encerramento do aplicativo.
        }
    }
}

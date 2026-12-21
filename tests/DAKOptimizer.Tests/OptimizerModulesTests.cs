using DAKOptimizer.Diagnostics;
using Xunit;

namespace DAKOptimizer.Tests;

public sealed class OptimizerModulesTests
{
    [Fact]
    public void InstallerPreviewValidatesExactIdAndDoesNotInvokeWinget()
    {
        var runner = new FakeRunner();
        var installer = new AppInstaller(runner);
        var preview = installer.Preview("Microsoft.PowerToys");
        Assert.True(preview.Valid);
        Assert.Contains("--exact", preview.Arguments);
        Assert.False(runner.Invoked);
        Assert.False(installer.Preview("bad id").Valid);
    }

    [Fact]
    public void InstallerDryRunAndMissingConfirmationNeverInvokeRunner()
    {
        var runner = new FakeRunner();
        var installer = new AppInstaller(runner);
        Assert.False(installer.Install("Contoso.App", true, true).Succeeded);
        Assert.False(installer.Install("Contoso.App", false, false).Succeeded);
        Assert.False(runner.Invoked);
    }

    [Fact]
    public void NetworkDnsChangeValidatesConfirmationAndAddresses()
    {
        var runner = new FakeRunner();
        var network = new NetworkOptimizer(runner);
        Assert.False(network.SetDnsServers("Ethernet", new[] { "1.1.1.1" }, false));
        Assert.False(network.SetDnsServers("Ethernet", new[] { "not-an-ip" }, true));
        Assert.True(network.SetDnsServers("Ethernet", new[] { "1.1.1.1", "8.8.8.8" }, true));
        Assert.True(runner.Invoked);
    }

    [Fact]
    public void StorageCleanerRefusesDeletionWithoutConfirmationAndAllowsApprovedTempFile()
    {
        var root = Path.Combine(Path.GetTempPath(), "dak-clean-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var file = Path.Combine(root, "candidate.tmp"); File.WriteAllText(file, "safe");
        try
        {
            var cleaner = new StorageCleaner(new[] { root });
            var candidate = Assert.Single(cleaner.Inventory());
            Assert.False(cleaner.Delete(new[] { candidate }, false).Single().Deleted);
            Assert.True(File.Exists(file));
            Assert.True(cleaner.Delete(new[] { candidate }, true).Single().Deleted);
            Assert.False(File.Exists(file));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private sealed class FakeRunner : IWindowsCommandRunner
    {
        public bool Invoked { get; private set; }
        public CommandResult Run(string fileName, string arguments)
        {
            Invoked = true;
            if (fileName.Equals("ipconfig.exe", StringComparison.OrdinalIgnoreCase))
                return new(0, "Ethernet:\n   DNS Servers . . . . . . . . . . : 1.1.1.1\n", "");
            return new(0, "", "");
        }
    }
}

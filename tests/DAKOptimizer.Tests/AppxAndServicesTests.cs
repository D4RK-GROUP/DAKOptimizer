using DAKOptimizer.Core;
using DAKOptimizer.Diagnostics;
using Xunit;

namespace DAKOptimizer.Tests;

public sealed class AppxAndServicesTests
{
    [Fact]
    public void AppxInventoryUsesInjectedRunnerAndIdentifiesEssentialPackage()
    {
        var runner = new FakeRunner("[{\"Name\":\"Microsoft.WindowsStore\",\"FullName\":\"Microsoft.WindowsStore_1.0\",\"Publisher\":\"CN=Microsoft\",\"Version\":\"1.0\"},{\"Name\":\"Contoso.App\",\"FullName\":\"Contoso.App_1.0\",\"Publisher\":\"CN=Contoso\",\"Version\":\"1.0\"}]");
        var assessments = new AppxManager(runner).Assess();
        Assert.True(assessments.Single(x => x.Package.Name == "Microsoft.WindowsStore").IsEssential);
        Assert.False(assessments.Single(x => x.Package.Name == "Contoso.App").IsEssential);
    }

    [Fact]
    public void AppxRemovalRequiresExplicitConfirmationAndProtectsEssentialPackage()
    {
        var runner = new FakeRunner("{\"Name\":\"Contoso.App\",\"FullName\":\"Contoso.App_1.0\",\"Publisher\":\"CN=Contoso\",\"Version\":\"1.0\"}");
        var manager = new AppxManager(runner);
        var denied = manager.Remove("Contoso.App_1.0", false);
        Assert.False(denied.Succeeded);
        Assert.False(runner.RemoveWasInvoked);
        var accepted = manager.Remove("Contoso.App_1.0", true);
        Assert.True(accepted.Succeeded);
        Assert.True(runner.RemoveWasInvoked);
    }

    [Fact]
    public void ServiceManagerCapturesAndRestoresStateUsingFakeBackend()
    {
        var backend = new FakeServiceBackend("OptionalService", "Running");
        var manager = new ServiceManager(backend);
        var before = manager.Capture("OptionalService");
        var changed = manager.SetRunning("OptionalService", false);
        Assert.Equal("Running", changed.Before.Status);
        Assert.Equal("Stopped", changed.After!.Status);
        var restored = manager.Restore(before);
        Assert.True(restored.Changed);
        Assert.Equal("Running", restored.After!.Status);
    }

    private sealed class FakeRunner : IWindowsCommandRunner
    {
        private readonly string _inventory;
        public bool RemoveWasInvoked { get; private set; }
        public FakeRunner(string inventory) => _inventory = inventory;
        public CommandResult Run(string fileName, string arguments)
        {
            if (arguments.Contains("Remove-AppxPackage", StringComparison.Ordinal)) { RemoveWasInvoked = true; return new(0, "", ""); }
            return new(0, _inventory, "");
        }
    }

    private sealed class FakeServiceBackend : IServiceBackend
    {
        private readonly string _name;
        private string _status;
        public FakeServiceBackend(string name, string status) { _name = name; _status = status; }
        public ServiceSnapshot Read(string name) => new(_name, _status, "Manual", DateTimeOffset.UtcNow);
        public void Start(string name) => _status = "Running";
        public void Stop(string name) => _status = "Stopped";
    }
}

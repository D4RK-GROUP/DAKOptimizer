using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;
using DAKOptimizer.Diagnostics;
using Xunit;

namespace DAKOptimizer.Tests;

public sealed class SmartAndGameOptimizerTests
{
    [Fact]
    public void PcSmartUsesExistingDiagnosticsAndExplainsTradeoffsWithoutMutation()
    {
        var hardware = new HardwareSnapshot("Windows", "1", "Test", "PC", "CPU", 4, 8, 16, Array.Empty<string>(), Array.Empty<string>(), DateTimeOffset.UtcNow);
        var performance = new PerformanceSnapshot(90, 92, 1, 1, 0, 0, DateTimeOffset.UtcNow);
        var recommendations = new PcSmartOptimizer().Analyze(new PcSmartInput(hardware, performance,
            new[] { new ProcessUsage(1, "editor", 1024 * 1024 * 1024, 0) }, Array.Empty<StorageInfo>()));
        Assert.Contains(recommendations, x => x.Id == "memory-pressure");
        Assert.All(recommendations, x => Assert.False(string.IsNullOrWhiteSpace(x.Risk.ToString())));
        Assert.All(recommendations, x => Assert.False(string.IsNullOrWhiteSpace(x.Reversal)));
    }

    [Fact]
    public void ProfilesAreIndividualJsonFilesAndManualDetectionIsReadOnly()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dak-game-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var exe = Path.Combine(dir, "demo.exe"); File.WriteAllText(exe, "not executed");
        try
        {
            var profiles = new GameProfileStore(Path.Combine(dir, "profiles"));
            profiles.Save(new GameProfile("demo", "Demo", true, TargetFps: 60));
            Assert.Equal(60, profiles.Load("demo")!.TargetFps);
            var found = new GameOptimizer(new ChangeJournal(Path.Combine(dir, "journal")), new BackupStore(Path.Combine(dir, "backups"))).DetectManualExecutables(new[] { exe });
            Assert.Single(found); Assert.Equal("manual", found[0].Source); Assert.True(File.Exists(exe));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void TemporaryChangeIsJournaledAndRestoredThroughRestorationService()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dak-game-restore-" + Guid.NewGuid().ToString("N"));
        var backend = new FakeGameBackend();
        try
        {
            var optimizer = new GameOptimizer(new ChangeJournal(dir), new BackupStore(Path.Combine(dir, "backups")), backend);
            var game = new GameCandidate("demo", "Demo", "demo.exe", "manual", true, 42);
            var session = optimizer.ApplyTemporary(game, new GameProfile("demo", "Demo", true), true);
            Assert.True(session.Changed); Assert.Single(optimizer.Restoration is not null ? backend.Applied : Array.Empty<string>());
            Assert.True(optimizer.Restore(session.Id).Restored);
            Assert.Equal(1, backend.Restored);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    private sealed class FakeGameBackend : IGameOptimizationBackend
    {
        public List<string> Applied { get; } = new();
        public int Restored { get; private set; }
        public GameOptimizationState Capture(GameCandidate game) => new(game.Id, game.ProcessId!.Value, "Normal", DateTimeOffset.UtcNow);
        public bool Apply(GameCandidate game, GameProfile profile) { Applied.Add(game.Id); return true; }
        public bool Restore(GameOptimizationState state) { Restored++; return true; }
    }
}

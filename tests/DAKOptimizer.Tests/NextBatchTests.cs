using DAKOptimizer.Core;
using DAKOptimizer.Core.Recovery;
using DAKOptimizer.Diagnostics;
using Xunit;

namespace DAKOptimizer.Tests;

public sealed class NextBatchTests
{
    [Fact]
    public void PrivacyRequiresExplicitConfirmationAndKeepsBackup()
    {
        var backend = new FakePrivacyBackend();
        var dir = Path.Combine(Path.GetTempPath(), "dak-privacy-" + Guid.NewGuid());
        var journal = new ChangeJournal(dir);
        var backups = new BackupStore(Path.Combine(dir, "backups"));
        var manager = new PrivacyTelemetryManager(backend, journal, backups);
        Assert.False(manager.Set("telemetry-allow", false, false).Changed);
        Assert.True(manager.Set("telemetry-allow", false, true).Changed);
        Assert.Single(journal.Records);
        Assert.NotNull(journal.Records[0].BackupPath);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void UnsupportedPrivacyControlIsDetectedWithoutMutation()
    {
        var backend = new FakePrivacyBackend();
        var result = new PrivacyTelemetryManager(backend).Set("unknown", false, true);
        Assert.False(result.Supported);
        Assert.False(result.Changed);
        Assert.Empty(backend.SetCalls);
    }

    [Fact]
    public void GamingBoostDoesNotApplyWithoutConfirmationAndRestoresSnapshot()
    {
        var backend = new FakeGamingBackend();
        var manager = new GamingBoostManager(backend);
        Assert.False(manager.ApplyTemporary(false).Applied);
        var snapshot = manager.Capture();
        Assert.True(manager.ApplyTemporary(true).Applied);
        Assert.True(manager.Restore(snapshot).Restored);
        Assert.Equal(1, backend.RestoreCalls);
    }

    [Fact]
    public void EmulatorDetectionIsReadOnlyAndCoversRequestedFamilies()
    {
        var found = new AndroidEmulatorDetector().Detect(new[]
        {
            ("HD-Player", (string?)@"C:\\BlueStacks\\HD-Player.exe"),
            ("dnplayer", (string?)@"C:\\LDPlayer\\dnplayer.exe"),
            ("MEmuHeadless", (string?)@"C:\\MEmu\\MEmuHeadless.exe")
        });
        Assert.All(found, x => Assert.True(x.Detected));
        Assert.All(found, x => Assert.Contains("nenhum arquivo", x.Risk));
    }

    [Fact]
    public void RestoreServiceRestoresIndividualJournalRecord()
    {
        var dir = Path.Combine(Path.GetTempPath(), "dak-restore-" + Guid.NewGuid());
        var journal = new ChangeJournal(dir);
        var backups = new BackupStore(Path.Combine(dir, "backups"));
        var id = "change-1";
        journal.Record(new ChangeRecord(id, "Fake", "x", "old", "new", true, DateTimeOffset.UtcNow));
        var called = false;
        var service = new RestorationService(journal, backups);
        service.Register("Fake", (_, _) => { called = true; return true; });
        Assert.True(service.Restore(id).Restored);
        Assert.True(called);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void ParameterValidationRejectsInvalidProcessLimit()
    {
        var manager = new GamingBoostManager(new FakeGamingBackend());
        Assert.Throws<ArgumentOutOfRangeException>(() => manager.CollectProcesses(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => manager.CollectProcesses(1001));
    }

    private sealed class FakePrivacyBackend : IPrivacyTelemetryBackend
    {
        public List<string> SetCalls { get; } = new();
        public PrivacyTelemetryState Read(string id) => id.Equals("telemetry-allow", StringComparison.OrdinalIgnoreCase)
            ? new(id, "Telemetry", true, true, RiskLevel.Caution, "fake", "review")
            : id.Equals("advertising-id", StringComparison.OrdinalIgnoreCase)
                ? new(id, "Advertising", true, true, RiskLevel.Caution, "fake", "review")
                : new(id, id, false, null, RiskLevel.Danger, "unknown", "none");
        public bool Set(string id, bool enabled) { SetCalls.Add(id); return true; }
    }

    private sealed class FakeGamingBackend : IGamingBoostBackend
    {
        public int RestoreCalls { get; private set; }
        public GamingSystemSnapshot Capture() => new("balanced", 10, 20, Array.Empty<string>(), DateTimeOffset.UtcNow);
        public bool ApplyTemporaryProfile() => true;
        public bool RestoreProfile(GamingSystemSnapshot snapshot) { RestoreCalls++; return true; }
    }
}

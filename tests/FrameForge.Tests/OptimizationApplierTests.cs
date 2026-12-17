using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Optimization.Adapters;
using FrameForge.Infrastructure.Storage;
using Xunit;

namespace FrameForge.Tests;

public sealed class OptimizationApplierTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"FrameForgeTests_{Guid.NewGuid():N}");

    [Fact]
    public void ApplyAndRestore_CreatesBackupUpdatesConfigAndRestoresOriginal()
    {
        Directory.CreateDirectory(_tempDir);
        var configPath = Path.Combine(_tempDir, "client.cfg");
        var backupRoot = Path.Combine(_tempDir, "Backups");
        var originalContent = "graphics.drawdistance \"1000\"\nwater.quality \"0\"\n";
        File.WriteAllText(configPath, originalContent);

        var adapterFactory = new ConfigAdapterFactory([new CfgConfigAdapter()]);
        var backupService = new FileBackupService(backupRoot);
        var applier = new OptimizationApplier(adapterFactory, backupService);

        var profile = new GameProfile(
            "test-game",
            "Test Game",
            "Unity",
            null,
            ConfigFormat.Cfg,
            new ConfigLocation(configPath),
            []);

        var game = new InstalledGame(profile, _tempDir, configPath, true, true);
        var plan = new OptimizationPlan(
            game,
            OptimizationGoal.Balanced,
            HardwareTier.MidRange,
            [
                new SettingChange("graphics.drawdistance", "Draw Distance", "World", "1000", "1500"),
                new SettingChange("water.quality", "Water Quality", "Effects", "0", "0")
            ],
            "Summary");

        var result = applier.Apply(plan);

        Assert.True(result.Success);
        Assert.Equal(1, result.AppliedChanges);
        Assert.NotNull(result.BackupPath);
        Assert.True(File.Exists(result.BackupPath));

        var updatedText = File.ReadAllText(configPath);
        Assert.Contains("graphics.drawdistance \"1500\"", updatedText);

        var restored = backupService.RestoreLatest("test-game", configPath);
        Assert.True(restored);
        Assert.Equal(originalContent, File.ReadAllText(configPath));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}

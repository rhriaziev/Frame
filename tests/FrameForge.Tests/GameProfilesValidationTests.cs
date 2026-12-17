using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Optimization.Adapters;
using FrameForge.Infrastructure.Storage;
using Xunit;

namespace FrameForge.Tests;

public sealed class GameProfilesValidationTests
{
    [Fact]
    public void AllBundledProfiles_LoadCleanlyAndGenerateValidPlans()
    {
        var profilesDir = Path.Combine(AppContext.BaseDirectory, "Profiles");
        var repository = new JsonGameProfileRepository(profilesDir);
        var profiles = repository.LoadAll();

        Assert.True(profiles.Count >= 7);
        Assert.Equal(profiles.Count, profiles.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var engine = new OptimizationEngine(new ConfigAdapterFactory([
            new IniConfigAdapter(),
            new XmlConfigAdapter(),
            new JsonConfigAdapter(),
            new CfgConfigAdapter(),
            new ValveKeyValuesAdapter()
        ]));

        var hardware = new HardwareProfile(
            new GpuInfo("NVIDIA GeForce RTX 3070", GpuVendor.Nvidia, 8UL * 1024 * 1024 * 1024, true, true),
            new CpuInfo("Intel Core i5-12400F", 6, 12),
            new MemoryInfo(16UL * 1024 * 1024 * 1024),
            new DisplayInfo(1920, 1080, 144));

        foreach (var profile in profiles)
        {
            Assert.NotEmpty(profile.Settings);
            var game = new InstalledGame(profile, null, null, false, false);

            foreach (var tier in Enum.GetValues<HardwareTier>())
            {
                var eval = new HardwareEvaluation(60, 60, 60, tier, tier, 1.0, 8.0);
                foreach (var goal in Enum.GetValues<OptimizationGoal>())
                {
                    var plan = engine.BuildPlan(game, hardware, eval, goal, null);
                    Assert.Equal(profile.Settings.Count, plan.Changes.Count);
                    Assert.All(plan.Changes, change => Assert.False(string.IsNullOrWhiteSpace(change.RecommendedValue)));
                }
            }
        }
    }
}

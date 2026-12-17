using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using Xunit;

namespace FrameForge.Tests;

public sealed class AutoConfigRecommenderTests
{
    private readonly HardwareScorer _scorer = new();

    [Fact]
    public void Recommend_SelectsCompetitiveForMultiplayerTitleOnHighRefreshMonitor()
    {
        var hw = CreateHardware("NVIDIA GeForce RTX 4060", 8.0, 2560, 1440, 180);
        var eval = _scorer.Evaluate(hw);
        var profile = CreateProfile("cs2", "Counter-Strike 2");

        var rec = AutoConfigRecommender.Recommend(profile, hw, eval);

        Assert.Equal(OptimizationGoal.Competitive, rec.Goal);
        Assert.Contains("180 Hz", rec.Reason);
    }

    [Fact]
    public void Recommend_SelectsBalancedForMidRange8GbGpuOnSinglePlayerTitle()
    {
        var hw = CreateHardware("NVIDIA GeForce RTX 4060", 8.0, 2560, 1440, 180);
        var eval = _scorer.Evaluate(hw);
        var profile = CreateProfile("rdr2", "Red Dead Redemption 2");

        var rec = AutoConfigRecommender.Recommend(profile, hw, eval);

        Assert.Equal(OptimizationGoal.Balanced, rec.Goal);
        Assert.Contains("RTX 4060", rec.Reason);
    }

    [Fact]
    public void Recommend_SelectsQualityForHighEndHighVramGpuOnSinglePlayerTitle()
    {
        var hw = CreateHardware("NVIDIA GeForce RTX 4090", 24.0, 2560, 1440, 144);
        var eval = _scorer.Evaluate(hw);
        var profile = CreateProfile("witcher3", "The Witcher 3: Wild Hunt");

        var rec = AutoConfigRecommender.Recommend(profile, hw, eval);

        Assert.Equal(OptimizationGoal.Quality, rec.Goal);
        Assert.Equal(HardwareTier.Enthusiast, rec.TargetTier);
    }

    [Fact]
    public void Recommend_SelectsCompetitiveForBudgetOrLowVramGpu()
    {
        var hw = CreateHardware("NVIDIA GeForce GTX 1060 6GB", 4.0, 1920, 1080, 60);
        var eval = _scorer.Evaluate(hw);
        var profile = CreateProfile("rdr2", "Red Dead Redemption 2");

        var rec = AutoConfigRecommender.Recommend(profile, hw, eval);

        Assert.Equal(OptimizationGoal.Competitive, rec.Goal);
    }

    [Fact]
    public void BuildDiffLines_FiltersUnchangedAndFormatsUnsetValues()
    {
        var changes = new[]
        {
            new SettingChange("shadow", "Shadow", "Shadows", null, "High"),
            new SettingChange("water", "Water", "Effects", "High", "High")
        };

        var lines = AutoConfigRecommender.BuildDiffLines(changes);

        Assert.Single(lines);
        Assert.Equal("shadow", lines[0].Key);
        Assert.Equal("unset", lines[0].BeforeValue);
        Assert.Equal("High", lines[0].AfterValue);
    }

    private static HardwareProfile CreateHardware(string gpuName, double vramGb, int width, int height, int refreshHz) =>
        new(
            new GpuInfo(gpuName, GpuVendor.Nvidia, (ulong)(vramGb * 1024d * 1024d * 1024d), SupportsDlss: true, SupportsRayTracing: true),
            new CpuInfo("Intel Core i5-12400F", 6, 12),
            new MemoryInfo(16UL * 1024UL * 1024UL * 1024UL),
            new DisplayInfo(width, height, refreshHz));

    private static GameProfile CreateProfile(string id, string name) =>
        new(id, name, "Engine", null, ConfigFormat.Ini, new ConfigLocation("config.ini"), []);
}
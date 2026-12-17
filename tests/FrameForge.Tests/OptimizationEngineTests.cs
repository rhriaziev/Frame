using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Optimization.Adapters;
using Xunit;

namespace FrameForge.Tests;

public sealed class OptimizationEngineTests
{
    private readonly OptimizationEngine _engine = new(
        new ConfigAdapterFactory([
            new IniConfigAdapter(),
            new XmlConfigAdapter(),
            new JsonConfigAdapter(),
            new CfgConfigAdapter(),
            new ValveKeyValuesAdapter()
        ]));

    private static GameProfile CreateSampleProfile() =>
        new(
            Id: "sample",
            Name: "Sample Game",
            Engine: "Custom",
            SteamAppId: "1",
            ConfigFormat: ConfigFormat.Ini,
            ConfigLocation: new ConfigLocation("sample.ini"),
            Settings:
            [
                new SettingDescriptor("width", "Width", "Display", new Dictionary<HardwareTier, string>
                {
                    [HardwareTier.Entry] = "$display.width",
                    [HardwareTier.Budget] = "$display.width",
                    [HardwareTier.MidRange] = "$display.width",
                    [HardwareTier.HighEnd] = "$display.width",
                    [HardwareTier.Enthusiast] = "$display.width"
                }),
                new SettingDescriptor("textures", "Textures", "Textures", new Dictionary<HardwareTier, string>
                {
                    [HardwareTier.Entry] = "Low",
                    [HardwareTier.Budget] = "Medium",
                    [HardwareTier.MidRange] = "High",
                    [HardwareTier.HighEnd] = "Ultra",
                    [HardwareTier.Enthusiast] = "Ultra"
                }),
                new SettingDescriptor("dlss", "DLSS", "Upscaling", new Dictionary<HardwareTier, string>
                {
                    [HardwareTier.Entry] = "Off",
                    [HardwareTier.Budget] = "Off",
                    [HardwareTier.MidRange] = "Off",
                    [HardwareTier.HighEnd] = "Off",
                    [HardwareTier.Enthusiast] = "Off"
                }),
                new SettingDescriptor("fsr", "FSR", "Upscaling", new Dictionary<HardwareTier, string>
                {
                    [HardwareTier.Entry] = "Off",
                    [HardwareTier.Budget] = "Off",
                    [HardwareTier.MidRange] = "Off",
                    [HardwareTier.HighEnd] = "Off",
                    [HardwareTier.Enthusiast] = "Off"
                })
            ],
            VramCaps:
            [
                new VramCapRule("textures", 4.5, "Medium")
            ],
            UpscalerRules:
            [
                new UpscalerRule("dlss", GpuVendor.Nvidia, true, OptimizationGoal.Competitive, null, "Performance"),
                new UpscalerRule("fsr", GpuVendor.Amd, false, OptimizationGoal.Competitive, null, "Balanced")
            ]);

    [Fact]
    public void BuildPlan_ShiftsTierByGoalAndExpandsTokens()
    {
        var profile = CreateSampleProfile();
        var game = new InstalledGame(profile, "C:\\Game", "C:\\Game\\sample.ini", true, true);
        var hardware = new HardwareProfile(
            new GpuInfo("NVIDIA GeForce RTX 4060", GpuVendor.Nvidia, 8UL * 1024 * 1024 * 1024, true, true),
            new CpuInfo("Core i5", 6, 12),
            new MemoryInfo(16UL * 1024 * 1024 * 1024),
            new DisplayInfo(2560, 1440, 165));
        var eval = new HardwareEvaluation(62, 68, 56, HardwareTier.MidRange, HardwareTier.MidRange, 0.78, 8.0);

        var competitive = _engine.BuildPlan(game, hardware, eval, OptimizationGoal.Competitive, "width=1920\ntextures=Ultra\ndlss=Off");
        var balanced = _engine.BuildPlan(game, hardware, eval, OptimizationGoal.Balanced, "width=1920\ntextures=Ultra\ndlss=Off");
        var quality = _engine.BuildPlan(game, hardware, eval, OptimizationGoal.Quality, "width=1920\ntextures=Ultra\ndlss=Off");

        Assert.Equal(HardwareTier.Budget, competitive.TargetTier);
        Assert.Equal(HardwareTier.MidRange, balanced.TargetTier);
        Assert.Equal(HardwareTier.HighEnd, quality.TargetTier);

        Assert.Equal("2560", competitive.Changes.Single(c => c.Key == "width").RecommendedValue);
        Assert.Equal("Performance", competitive.Changes.Single(c => c.Key == "dlss").RecommendedValue);
        Assert.Equal("Off", competitive.Changes.Single(c => c.Key == "fsr").RecommendedValue);
        Assert.True(competitive.Changes.Single(c => c.Key == "width").IsChanged);
    }

    [Fact]
    public void BuildPlan_EnforcesVramCapOnLowVramGpu()
    {
        var profile = CreateSampleProfile();
        var game = new InstalledGame(profile, null, null, false, false);
        var hardware = new HardwareProfile(
            new GpuInfo("AMD Radeon RX 6500 XT", GpuVendor.Amd, 4UL * 1024 * 1024 * 1024, false, false),
            new CpuInfo("Ryzen 5", 6, 12),
            new MemoryInfo(16UL * 1024 * 1024 * 1024),
            new DisplayInfo(1920, 1080, 60));
        var eval = new HardwareEvaluation(55, 65, 57, HardwareTier.MidRange, HardwareTier.MidRange, 1.0, 4.0);

        var plan = _engine.BuildPlan(game, hardware, eval, OptimizationGoal.Competitive, null);

        Assert.Equal("Medium", plan.Changes.Single(c => c.Key == "textures").RecommendedValue);
        Assert.Equal("Balanced", plan.Changes.Single(c => c.Key == "fsr").RecommendedValue);
    }
}

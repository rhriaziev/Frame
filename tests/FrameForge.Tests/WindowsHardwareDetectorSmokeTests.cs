using FrameForge.Core.Hardware;
using FrameForge.Infrastructure.Discovery;
using FrameForge.Infrastructure.Hardware;
using FrameForge.Infrastructure.Storage;
using FrameForge.Infrastructure.Telemetry;
using Xunit;
using Xunit.Abstractions;

namespace FrameForge.Tests;

public sealed class WindowsHardwareDetectorSmokeTests(ITestOutputHelper output)
{
    [Fact]
    public void Detect_ReturnsValidHardwareProfileOnWindows()
    {
        var detector = new WindowsHardwareDetector();
        var profile = detector.Detect();

        output.WriteLine($"GPU: {profile.Gpu.Name} | Vendor: {profile.Gpu.Vendor} | VRAM: {profile.Gpu.VramGb} GB | DLSS: {profile.Gpu.SupportsDlss}");
        output.WriteLine($"CPU: {profile.Cpu.Name} ({profile.Cpu.PhysicalCores}C/{profile.Cpu.LogicalProcessors}T)");
        output.WriteLine($"RAM: {profile.Memory.TotalGb} GB | Display: {profile.Display.Width}x{profile.Display.Height}@{profile.Display.RefreshRateHz}Hz");

        Assert.False(string.IsNullOrWhiteSpace(profile.Gpu.Name));
        Assert.True(profile.Gpu.VramGb >= 1.0);
        Assert.True(profile.Cpu.PhysicalCores >= 1);
        Assert.True(profile.Memory.TotalGb >= 1.0);
        Assert.True(profile.Display.Width >= 640);
        Assert.True(profile.Display.Height >= 480);

        var scorer = new HardwareScorer();
        var eval = scorer.Evaluate(profile);
        output.WriteLine($"Score: GPU={eval.GpuScore} CPU={eval.CpuScore} Effective={eval.EffectiveScore} Native={eval.NativeTier} Adjusted={eval.ResolutionAdjustedTier}");
        Assert.InRange(eval.EffectiveScore, 5, 100);
    }

    [Fact]
    public void Discovery_DiscoversProfilesWithoutThrowing()
    {
        var profiles = new JsonGameProfileRepository(Path.Combine(AppContext.BaseDirectory, "Profiles")).LoadAll();
        var discovery = new WindowsGameDiscoveryService();

        var games = discovery.Discover(profiles);

        foreach (var game in games)
        {
            output.WriteLine($"{game.Profile.Name}: Installed={game.IsInstalled}, ConfigExists={game.ConfigExists}, Logo={!string.IsNullOrEmpty(game.LogoImagePath)}, Hero={!string.IsNullOrEmpty(game.HeroImagePath)}");
        }

        Assert.Equal(profiles.Count, games.Count);
        Assert.All(games, g => Assert.NotNull(g.Profile));
    }

    [Fact]
    public void Telemetry_SamplesLiveGpuCpuAndMemoryOnWindows()
    {
        using var telemetry = new WindowsTelemetryService(new WindowsHardwareDetector());
        _ = telemetry.Sample();
        Thread.Sleep(250);
        var snapshot = telemetry.Sample();

        output.WriteLine($"GPU ({snapshot.Gpu.Source}): Load={snapshot.Gpu.LoadPercent}% Temp={snapshot.Gpu.TemperatureC}C VRAM={snapshot.Gpu.VramUsedGb}/{snapshot.Gpu.VramTotalGb}GB Core={snapshot.Gpu.CoreClockMhz}MHz Power={snapshot.Gpu.PowerWatts}W");
        output.WriteLine($"CPU: Load={snapshot.Cpu.LoadPercent}% Clock={snapshot.Cpu.EffectiveClockMhz}MHz Temp={snapshot.Cpu.TemperatureC}C");
        output.WriteLine($"RAM: {snapshot.Memory.UsedGb}/{snapshot.Memory.TotalGb}GB ({snapshot.Memory.UsagePercent:0}%)");

        Assert.True(snapshot.Gpu.VramTotalGb >= 1.0);
        Assert.True(snapshot.Memory.TotalGb >= 1.0);
        Assert.InRange(snapshot.Cpu.LoadPercent, 0.0, 100.0);
    }
}

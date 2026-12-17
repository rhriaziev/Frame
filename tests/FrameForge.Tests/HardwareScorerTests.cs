using FrameForge.Core.Hardware;
using Xunit;

namespace FrameForge.Tests;

public sealed class HardwareScorerTests
{
    private readonly HardwareScorer _scorer = new();

    [Fact]
    public void Evaluate_Rtx4060At1080p_ScoresHigherThanAt1440pAnd4K()
    {
        var gpu = new GpuInfo("NVIDIA GeForce RTX 4060", GpuVendor.Nvidia, 8UL * 1024 * 1024 * 1024, true, true);
        var cpu = new CpuInfo("Intel Core i5-12400F", 6, 12);
        var ram = new MemoryInfo(16UL * 1024 * 1024 * 1024);

        var eval1080 = _scorer.Evaluate(new HardwareProfile(gpu, cpu, ram, new DisplayInfo(1920, 1080, 144)));
        var eval1440 = _scorer.Evaluate(new HardwareProfile(gpu, cpu, ram, new DisplayInfo(2560, 1440, 144)));
        var eval4K = _scorer.Evaluate(new HardwareProfile(gpu, cpu, ram, new DisplayInfo(3840, 2160, 60)));

        Assert.True(eval1080.EffectiveScore > eval1440.EffectiveScore);
        Assert.True(eval1440.EffectiveScore > eval4K.EffectiveScore);
        Assert.Equal(HardwareTier.MidRange, eval1440.ResolutionAdjustedTier);
        Assert.Equal(8.0, eval1440.VramGb);
    }

    [Fact]
    public void Evaluate_Rtx4090WithHighEndCpu_ReachesEnthusiastTier()
    {
        var profile = new HardwareProfile(
            new GpuInfo("NVIDIA GeForce RTX 4090", GpuVendor.Nvidia, 24UL * 1024 * 1024 * 1024, true, true),
            new CpuInfo("AMD Ryzen 7 7800X3D", 8, 16),
            new MemoryInfo(64UL * 1024 * 1024 * 1024),
            new DisplayInfo(2560, 1440, 240));

        var eval = _scorer.Evaluate(profile);

        Assert.Equal(HardwareTier.Enthusiast, eval.NativeTier);
        Assert.True(eval.GpuScore >= 95);
    }

    [Fact]
    public void Evaluate_Gtx1060With8GbRam_FallsIntoEntryOrBudgetTier()
    {
        var profile = new HardwareProfile(
            new GpuInfo("NVIDIA GeForce GTX 1060 6GB", GpuVendor.Nvidia, 6UL * 1024 * 1024 * 1024, false, false),
            new CpuInfo("Intel Core i5-7400", 4, 4),
            new MemoryInfo(8UL * 1024 * 1024 * 1024),
            new DisplayInfo(1920, 1080, 60));

        var eval = _scorer.Evaluate(profile);

        Assert.True(eval.ResolutionAdjustedTier is HardwareTier.Entry or HardwareTier.Budget);
    }

    [Fact]
    public void GpuCatalog_Rtx4060TiBeatsRtx4060_AvoidingPrefixCollision()
    {
        var rtx4060 = new GpuInfo("NVIDIA GeForce RTX 4060", GpuVendor.Nvidia, 8UL * 1024 * 1024 * 1024, true, true);
        var rtx4060Ti = new GpuInfo("NVIDIA GeForce RTX 4060 Ti", GpuVendor.Nvidia, 8UL * 1024 * 1024 * 1024, true, true);

        Assert.True(GpuCatalog.EstimateScore(rtx4060Ti) > GpuCatalog.EstimateScore(rtx4060));
    }

    [Fact]
    public void GpuCatalog_UnlistedGpu_FallsBackToVramEstimate()
    {
        var unlisted = new GpuInfo("Custom Experimental GPU", GpuVendor.Unknown, 16UL * 1024 * 1024 * 1024, false, false);

        var score = GpuCatalog.EstimateScore(unlisted);

        Assert.Equal(74, score);
    }
}

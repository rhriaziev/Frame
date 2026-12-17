namespace FrameForge.Core.Hardware;

public sealed class HardwareScorer : IHardwareScorer
{
    private const double ReferencePixels1080P = 1920d * 1080d;

    public HardwareEvaluation Evaluate(HardwareProfile profile)
    {
        var gpuScore = GpuCatalog.EstimateScore(profile.Gpu);
        var cpuScore = EstimateCpuScore(profile.Cpu);
        var ramPenalty = profile.Memory.TotalGb switch
        {
            < 8.0 => 14,
            < 12.0 => 7,
            _ => 0
        };

        var nativeScore = Math.Clamp((int)Math.Round(gpuScore * 0.82 + cpuScore * 0.18) - ramPenalty, 5, 100);
        var resolutionScaleFactor = ComputeResolutionScaleFactor(profile.Display);
        var adjustedGpuScore = gpuScore * resolutionScaleFactor;
        var effectiveScore = Math.Clamp((int)Math.Round(adjustedGpuScore * 0.82 + cpuScore * 0.18) - ramPenalty, 5, 100);

        return new HardwareEvaluation(
            GpuScore: gpuScore,
            CpuScore: cpuScore,
            EffectiveScore: effectiveScore,
            NativeTier: MapScoreToTier(nativeScore),
            ResolutionAdjustedTier: MapScoreToTier(effectiveScore),
            ResolutionScaleFactor: Math.Round(resolutionScaleFactor, 2),
            VramGb: profile.Gpu.VramGb);
    }

    private static double ComputeResolutionScaleFactor(DisplayInfo display)
    {
        var pixelCount = display.PixelCount > 0 ? display.PixelCount : (long)ReferencePixels1080P;
        var ratio = ReferencePixels1080P / pixelCount;
        var factor = Math.Pow(ratio, 0.42);
        return Math.Clamp(factor, 0.50, 1.15);
    }

    private static int EstimateCpuScore(CpuInfo cpu)
    {
        var coreScore = cpu.PhysicalCores switch
        {
            >= 16 => 92,
            >= 12 => 84,
            >= 8 => 75,
            >= 6 => 64,
            >= 4 => 44,
            _ => 24
        };

        var threadBonus = cpu.LogicalProcessors > cpu.PhysicalCores ? 4 : 0;
        var generationBonus = EstimateCpuArchitectureBonus(cpu.Name);
        return Math.Clamp(coreScore + threadBonus + generationBonus, 15, 100);
    }

    private static int EstimateCpuArchitectureBonus(string cpuName)
    {
        if (string.IsNullOrWhiteSpace(cpuName))
        {
            return 0;
        }

        var lower = cpuName.ToLowerInvariant();
        if (lower.Contains("x3d") || lower.Contains("9950") || lower.Contains("9800") || lower.Contains("7800") || lower.Contains("14900") || lower.Contains("14700") || lower.Contains("285k"))
        {
            return 8;
        }

        if (lower.Contains("7600") || lower.Contains("7700") || lower.Contains("13600") || lower.Contains("13700") || lower.Contains("14600") || lower.Contains("12600") || lower.Contains("5800"))
        {
            return 5;
        }

        if (lower.Contains("11600") || lower.Contains("11700") || lower.Contains("5600") || lower.Contains("12400"))
        {
            return 2;
        }

        if (lower.Contains("pentium") || lower.Contains("celeron") || lower.Contains("athlon") || lower.Contains("fx-"))
        {
            return -12;
        }

        return 0;
    }

    private static HardwareTier MapScoreToTier(int score) => score switch
    {
        < 28 => HardwareTier.Entry,
        < 45 => HardwareTier.Budget,
        < 64 => HardwareTier.MidRange,
        < 82 => HardwareTier.HighEnd,
        _ => HardwareTier.Enthusiast
    };
}

namespace FrameForge.Core.Hardware;

public sealed record HardwareEvaluation(
    int GpuScore,
    int CpuScore,
    int EffectiveScore,
    HardwareTier NativeTier,
    HardwareTier ResolutionAdjustedTier,
    double ResolutionScaleFactor,
    double VramGb);

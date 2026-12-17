using FrameForge.Core.Games;
using FrameForge.Core.Hardware;

namespace FrameForge.Core.Optimization;

public sealed record AutoRecommendation(
    OptimizationGoal Goal,
    HardwareTier TargetTier,
    string Reason);

public sealed record ConfigDiffLine(
    string Key,
    string BeforeValue,
    string AfterValue);

public static class AutoConfigRecommender
{
    public static AutoRecommendation Recommend(
        GameProfile profile,
        HardwareProfile hardware,
        HardwareEvaluation evaluation)
    {
        var isCompetitiveTitle = IsCompetitiveTitle(profile.Id);
        var gpuShort = ShortenGpuName(hardware.Gpu.Name);
        var resText = $"{hardware.Display.Width}×{hardware.Display.Height}";

        OptimizationGoal goal;
        string focusText;

        if (isCompetitiveTitle && (hardware.Display.RefreshRateHz >= 120 || evaluation.ResolutionAdjustedTier <= HardwareTier.MidRange))
        {
            goal = OptimizationGoal.Competitive;
            focusText = $"Competitive selected for {hardware.Display.RefreshRateHz} Hz target";
        }
        else if (evaluation.ResolutionAdjustedTier >= HardwareTier.HighEnd && hardware.Gpu.VramGb >= 10.0)
        {
            goal = OptimizationGoal.Quality;
            focusText = $"Quality selected for {gpuShort} ({hardware.Gpu.VramGb:0.#} GB VRAM) at {resText}";
        }
        else if (evaluation.ResolutionAdjustedTier <= HardwareTier.Budget || hardware.Gpu.VramGb < 6.0)
        {
            goal = OptimizationGoal.Competitive;
            focusText = $"Competitive selected for smoother FPS on {gpuShort} at {resText}";
        }
        else
        {
            goal = OptimizationGoal.Balanced;
            focusText = $"Balanced selected for {gpuShort} ({hardware.Gpu.VramGb:0.#} GB) at {resText}";
        }

        var numericTier = (int)evaluation.ResolutionAdjustedTier;
        var targetTier = goal switch
        {
            OptimizationGoal.Competitive => (HardwareTier)Math.Max((int)HardwareTier.Entry, numericTier - 1),
            OptimizationGoal.Quality when hardware.Gpu.VramGb >= 8.0 => (HardwareTier)Math.Min((int)HardwareTier.Enthusiast, numericTier + 1),
            _ => evaluation.ResolutionAdjustedTier
        };

        return new AutoRecommendation(goal, targetTier, focusText);
    }

    public static IReadOnlyList<ConfigDiffLine> BuildDiffLines(IReadOnlyList<SettingChange> selectedChanges)
    {
        return selectedChanges
            .Where(c => c.IsChanged)
            .Select(c => new ConfigDiffLine(
                c.Key,
                string.IsNullOrWhiteSpace(c.CurrentValue) ? "unset" : c.CurrentValue,
                c.RecommendedValue))
            .ToList();
    }

    private static bool IsCompetitiveTitle(string profileId) =>
        string.Equals(profileId, "cs2", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(profileId, "rust", StringComparison.OrdinalIgnoreCase);

    private static string ShortenGpuName(string name) =>
        name
            .Replace("NVIDIA GeForce ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("AMD Radeon ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();
}
using System.Globalization;
using FrameForge.Core.Games;
using FrameForge.Core.Hardware;

namespace FrameForge.Core.Optimization;

public sealed class OptimizationEngine(IConfigAdapterFactory adapterFactory) : IOptimizationEngine
{
    public OptimizationPlan BuildPlan(
        InstalledGame game,
        HardwareProfile hardware,
        HardwareEvaluation evaluation,
        OptimizationGoal goal)
    {
        string? content = null;
        if (game.ConfigFilePath is not null && File.Exists(game.ConfigFilePath))
        {
            content = File.ReadAllText(game.ConfigFilePath);
        }

        return BuildPlan(game, hardware, evaluation, goal, content);
    }

    public OptimizationPlan BuildPlan(
        InstalledGame game,
        HardwareProfile hardware,
        HardwareEvaluation evaluation,
        OptimizationGoal goal,
        string? currentConfigContent)
    {
        var targetTier = ComputeTargetTier(evaluation.ResolutionAdjustedTier, goal, hardware.Gpu.VramGb);
        var adapter = adapterFactory.GetAdapter(game.Profile.ConfigFormat);
        var keys = game.Profile.Settings.Select(s => s.Key);
        var currentValues = string.IsNullOrEmpty(currentConfigContent)
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : adapter.ReadValues(currentConfigContent, keys);

        var recommendedByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var setting in game.Profile.Settings)
        {
            var rawValue = ResolveTierValue(setting.TierValues, targetTier);
            recommendedByKey[setting.Key] = ExpandTokens(rawValue, hardware.Display);
        }

        if (game.Profile.VramCaps is not null)
        {
            foreach (var cap in game.Profile.VramCaps)
            {
                if (hardware.Gpu.VramGb < cap.MaxVramGbExclusive && recommendedByKey.ContainsKey(cap.SettingKey))
                {
                    recommendedByKey[cap.SettingKey] = ExpandTokens(cap.CappedValue, hardware.Display);
                }
            }
        }

        if (game.Profile.UpscalerRules is not null)
        {
            foreach (var rule in game.Profile.UpscalerRules)
            {
                if (MatchesUpscalerRule(rule, hardware, goal) && recommendedByKey.ContainsKey(rule.SettingKey))
                {
                    recommendedByKey[rule.SettingKey] = ExpandTokens(rule.Value, hardware.Display);
                }
            }
        }

        var changes = game.Profile.Settings
            .Select(setting =>
            {
                currentValues.TryGetValue(setting.Key, out var currentVal);
                var recommended = recommendedByKey[setting.Key];
                return new SettingChange(setting.Key, setting.DisplayName, setting.Category, currentVal, recommended);
            })
            .ToList();

        var changedCount = changes.Count(c => c.IsChanged);
        var summary = $"{targetTier} preset for {hardware.Display.Width}x{hardware.Display.Height} ({goal}) — {changedCount} of {changes.Count} settings differ.";

        return new OptimizationPlan(game, goal, targetTier, changes, summary);
    }

    private static HardwareTier ComputeTargetTier(HardwareTier baseTier, OptimizationGoal goal, double vramGb)
    {
        var numeric = (int)baseTier;
        var shifted = goal switch
        {
            OptimizationGoal.Competitive => Math.Max((int)HardwareTier.Entry, numeric - 1),
            OptimizationGoal.Quality when vramGb >= 8.0 => Math.Min((int)HardwareTier.Enthusiast, numeric + 1),
            _ => numeric
        };

        return (HardwareTier)shifted;
    }

    private static string ResolveTierValue(IReadOnlyDictionary<HardwareTier, string> tierValues, HardwareTier targetTier)
    {
        if (tierValues.TryGetValue(targetTier, out var exact))
        {
            return exact;
        }

        var ordered = tierValues
            .OrderBy(kvp => Math.Abs((int)kvp.Key - (int)targetTier))
            .ThenBy(kvp => (int)kvp.Key)
            .FirstOrDefault();

        return ordered.Value ?? string.Empty;
    }

    private static bool MatchesUpscalerRule(UpscalerRule rule, HardwareProfile hardware, OptimizationGoal goal)
    {
        if (rule.RequiredVendor.HasValue && hardware.Gpu.Vendor != rule.RequiredVendor.Value)
        {
            return false;
        }

        if (rule.RequiresDlss && !hardware.Gpu.SupportsDlss)
        {
            return false;
        }

        if (rule.RequiredGoal.HasValue && rule.RequiredGoal.Value != goal)
        {
            return false;
        }

        if (rule.MinDisplayHeight.HasValue && hardware.Display.Height < rule.MinDisplayHeight.Value)
        {
            return false;
        }

        return true;
    }

    private static string ExpandTokens(string value, DisplayInfo display) =>
        value
            .Replace("$display.width", display.Width.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("$display.height", display.Height.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase)
            .Replace("$display.refreshRate", display.RefreshRateHz.ToString(CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
}

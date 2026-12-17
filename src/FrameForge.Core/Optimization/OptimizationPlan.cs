using FrameForge.Core.Games;
using FrameForge.Core.Hardware;

namespace FrameForge.Core.Optimization;

public sealed record OptimizationPlan(
    InstalledGame Game,
    OptimizationGoal Goal,
    HardwareTier TargetTier,
    IReadOnlyList<SettingChange> Changes,
    string Summary)
{
    public int ChangedCount => Changes.Count(c => c.IsChanged);
}

namespace FrameForge.Core.Optimization;

public interface IOptimizationApplier
{
    ApplyResult Apply(OptimizationPlan plan);
}

using FrameForge.Core.Games;
using FrameForge.Core.Hardware;

namespace FrameForge.Core.Optimization;

public interface IOptimizationEngine
{
    OptimizationPlan BuildPlan(
        InstalledGame game,
        HardwareProfile hardware,
        HardwareEvaluation evaluation,
        OptimizationGoal goal);

    OptimizationPlan BuildPlan(
        InstalledGame game,
        HardwareProfile hardware,
        HardwareEvaluation evaluation,
        OptimizationGoal goal,
        string? currentConfigContent);
}

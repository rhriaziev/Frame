namespace FrameForge.Core.Hardware;

public interface IHardwareScorer
{
    HardwareEvaluation Evaluate(HardwareProfile profile);
}

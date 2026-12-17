using FrameForge.Core.Games;

namespace FrameForge.Core.Telemetry;

public sealed record RunningGameMatch(
    string GameId,
    string ProcessName,
    int ProcessId);

public interface IProcessMonitor
{
    RunningGameMatch? FindRunningGame(IReadOnlyList<GameProfile> profiles);
}
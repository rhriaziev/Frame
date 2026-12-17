namespace FrameForge.Core.Telemetry;

public interface ITelemetryService : IDisposable
{
    bool IsEtwRunning { get; }
    void Start();
    void Stop();
    TelemetrySnapshot Sample(bool includeDesktopFrames = false);
}

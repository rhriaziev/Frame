namespace FrameForge.Core.Telemetry;

public enum FramePacingState
{
    Idle = 0,
    Smooth = 1,
    Stutter = 2,
    Freeze = 3
}

public sealed record GpuTelemetry(
    double LoadPercent,
    double? TemperatureC,
    double VramUsedGb,
    double VramTotalGb,
    int? CoreClockMhz,
    int? MemoryClockMhz,
    double? PowerWatts,
    int? FanSpeedPercent,
    string Source)
{
    public double VramUsagePercent => VramTotalGb > 0
        ? Math.Clamp(VramUsedGb / VramTotalGb * 100.0, 0.0, 100.0)
        : 0.0;
}

public sealed record CpuTelemetry(
    double LoadPercent,
    int? EffectiveClockMhz,
    double? TemperatureC);

public sealed record MemoryTelemetry(
    double UsedGb,
    double TotalGb)
{
    public double UsagePercent => TotalGb > 0
        ? Math.Clamp(UsedGb / TotalGb * 100.0, 0.0, 100.0)
        : 0.0;
}

public sealed record FrameTelemetry(
    double? Fps,
    double? OnePercentLowFps,
    double? FrameTimeMs,
    double? PresentLatencyMs,
    double SystemLatencyMs,
    string ActiveProcessName,
    bool IsEtwActive,
    bool IsGameActive,
    double? MaxFrameTimeMs = null,
    double? FrameTimeJitterMs = null,
    int StutterCount = 0,
    FramePacingState PacingState = FramePacingState.Idle,
    IReadOnlyList<double>? RecentFrameTimesMs = null);

public sealed record TelemetrySnapshot(
    DateTime TimestampUtc,
    GpuTelemetry Gpu,
    CpuTelemetry Cpu,
    MemoryTelemetry Memory,
    FrameTelemetry Frame);

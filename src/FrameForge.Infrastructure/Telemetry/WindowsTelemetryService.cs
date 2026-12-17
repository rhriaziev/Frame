using System.Diagnostics;
using FrameForge.Core.Hardware;
using FrameForge.Core.Telemetry;

namespace FrameForge.Infrastructure.Telemetry;

public sealed class WindowsTelemetryService : ITelemetryService
{
    private readonly NvmlGpuProbe _nvml = new();
    private readonly SystemMetricsNative _systemMetrics = new();
    private readonly FrameMetricsCalculator _frameCalculator = new(1500.0);
    private readonly EtwFrameMonitor _etwMonitor;
    private readonly Stopwatch _sessionClock = Stopwatch.StartNew();
    private readonly double _staticVramTotalGb;

    public WindowsTelemetryService(IHardwareDetector hardwareDetector)
    {
        _etwMonitor = new EtwFrameMonitor(_frameCalculator);
        try
        {
            _staticVramTotalGb = hardwareDetector.Detect().Gpu.VramGb;
        }
        catch
        {
            _staticVramTotalGb = 0.0;
        }
    }

    public bool IsEtwRunning => _etwMonitor.IsRunning;

    public void Start() => _etwMonitor.Start();

    public void Stop() => _etwMonitor.Stop();

    public TelemetrySnapshot Sample(bool includeDesktopFrames = false)
    {
        var gpu = _nvml.TrySample() ?? new GpuTelemetry(
            LoadPercent: _systemMetrics.SampleGpu3DEngineFallbackLoad(),
            TemperatureC: null,
            VramUsedGb: 0,
            VramTotalGb: _staticVramTotalGb,
            CoreClockMhz: null,
            MemoryClockMhz: null,
            PowerWatts: null,
            FanSpeedPercent: null,
            Source: "PerformanceCounter");

        var cpu = _systemMetrics.SampleCpu();
        var memory = _systemMetrics.SampleMemory();
        var systemLatency = _systemMetrics.MeasureSchedulingLatencyMs();
        var frame = _frameCalculator.GetSnapshot(
            _sessionClock.Elapsed.TotalMilliseconds,
            systemLatency,
            _etwMonitor.IsRunning,
            includeDesktopFrames);

        return new TelemetrySnapshot(DateTime.UtcNow, gpu, cpu, memory, frame);
    }

    public void Dispose()
    {
        _etwMonitor.Dispose();
        _nvml.Dispose();
        _systemMetrics.Dispose();
    }
}

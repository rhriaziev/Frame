namespace FrameForge.Core.Telemetry;

public sealed class FrameMetricsCalculator
{
    private const int MaxRecentFrameDeltas = 90;

    private static readonly HashSet<string> DesktopProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "dwm",
        "explorer",
        "csrss",
        "frameforge",
        "frameforge.app",
        "visualverify",
        "applicationframehost",
        "shellexperiencehost",
        "searchhost",
        "startmenuexperiencehost",
        "textinputhost"
    };

    private readonly object _sync = new();
    private readonly double _windowMs;
    private readonly Dictionary<int, ProcessFrameBuffer> _buffers = [];

    public FrameMetricsCalculator(double windowMs = 1500.0)
    {
        _windowMs = Math.Max(250.0, windowMs);
    }

    public void RecordPresentStart(int processId, string processName, double timestampMs)
    {
        if (processId <= 0 || string.IsNullOrWhiteSpace(processName))
        {
            return;
        }

        lock (_sync)
        {
            var buffer = GetOrCreateBuffer(processId, processName);
            buffer.PendingStartMs = timestampMs;
            PruneOldSamples(buffer, timestampMs);
        }
    }

    public void RecordPresentStop(int processId, double timestampMs)
    {
        if (processId <= 0)
        {
            return;
        }

        lock (_sync)
        {
            if (!_buffers.TryGetValue(processId, out var buffer))
            {
                return;
            }

            double? latencyMs = null;
            if (buffer.PendingStartMs.HasValue)
            {
                var elapsed = timestampMs - buffer.PendingStartMs.Value;
                if (elapsed is >= 0.0 and <= 500.0)
                {
                    latencyMs = elapsed;
                }

                buffer.PendingStartMs = null;
            }

            AppendSample(buffer, timestampMs, latencyMs);
        }
    }

    public void RecordFrame(int processId, string processName, double timestampMs, double? presentLatencyMs = null)
    {
        if (processId <= 0 || string.IsNullOrWhiteSpace(processName))
        {
            return;
        }

        lock (_sync)
        {
            var buffer = GetOrCreateBuffer(processId, processName);
            AppendSample(buffer, timestampMs, presentLatencyMs);
        }
    }

    public FrameTelemetry GetSnapshot(double nowMs, double systemLatencyMs, bool isEtwActive, bool includeDesktop)
    {
        lock (_sync)
        {
            var cutoff = nowMs - _windowMs;
            ProcessFrameBuffer? best = null;

            foreach (var pair in _buffers.ToList())
            {
                var buffer = pair.Value;
                PruneOldSamples(buffer, nowMs);

                if (buffer.Samples.Count == 0)
                {
                    _buffers.Remove(pair.Key);
                    continue;
                }

                if (!includeDesktop && DesktopProcessNames.Contains(buffer.ProcessName))
                {
                    continue;
                }

                if (buffer.Samples[^1].TimestampMs < cutoff)
                {
                    continue;
                }

                if (best is null || buffer.Samples.Count > best.Samples.Count)
                {
                    best = buffer;
                }
            }

            if (best is null || best.Samples.Count < 2)
            {
                return new FrameTelemetry(
                    Fps: null,
                    OnePercentLowFps: null,
                    FrameTimeMs: null,
                    PresentLatencyMs: null,
                    SystemLatencyMs: Math.Round(systemLatencyMs, 2),
                    ActiveProcessName: best?.ProcessName ?? "Idle",
                    IsEtwActive: isEtwActive,
                    IsGameActive: false);
            }

            var deltas = new List<double>(best.Samples.Count - 1);
            for (var i = 1; i < best.Samples.Count; i++)
            {
                var dt = best.Samples[i].TimestampMs - best.Samples[i - 1].TimestampMs;
                if (dt is > 0.1 and <= 1000.0)
                {
                    deltas.Add(Math.Round(dt, 2));
                }
            }

            if (deltas.Count == 0)
            {
                return new FrameTelemetry(
                    Fps: null,
                    OnePercentLowFps: null,
                    FrameTimeMs: null,
                    PresentLatencyMs: null,
                    SystemLatencyMs: Math.Round(systemLatencyMs, 2),
                    ActiveProcessName: best.ProcessName,
                    IsEtwActive: isEtwActive,
                    IsGameActive: false);
            }

            var recentDeltas = deltas.Count > MaxRecentFrameDeltas
                ? deltas.GetRange(deltas.Count - MaxRecentFrameDeltas, MaxRecentFrameDeltas)
                : deltas.ToList();

            var avgFrameTime = deltas.Average();
            var fps = 1000.0 / avgFrameTime;

            var sorted = deltas.OrderBy(d => d).ToList();
            var p50 = Percentile(sorted, 0.50);
            var p95 = Percentile(sorted, 0.95);
            var p99 = Percentile(sorted, 0.99);
            var maxFrameTime = sorted[^1];
            var jitter = Math.Max(0.0, p95 - p50);
            var onePercentLowFps = p99 > 0 ? 1000.0 / p99 : fps;

            var stutterThreshold = Math.Max(avgFrameTime * 1.75, avgFrameTime + 12.0);
            var stutterCount = deltas.Count(d => d >= stutterThreshold);

            var pacingState = maxFrameTime >= 60.0 || (maxFrameTime >= avgFrameTime * 3.0 && maxFrameTime >= 35.0)
                ? FramePacingState.Freeze
                : stutterCount > 0
                    ? FramePacingState.Stutter
                    : FramePacingState.Smooth;

            var latencies = best.Samples
                .Where(s => s.PresentLatencyMs.HasValue)
                .Select(s => s.PresentLatencyMs!.Value)
                .ToList();

            double? avgPresentLatency = latencies.Count > 0 ? Math.Round(latencies.Average(), 2) : null;

            return new FrameTelemetry(
                Fps: Math.Round(fps, 1),
                OnePercentLowFps: Math.Round(onePercentLowFps, 1),
                FrameTimeMs: Math.Round(avgFrameTime, 1),
                PresentLatencyMs: avgPresentLatency,
                SystemLatencyMs: Math.Round(systemLatencyMs, 2),
                ActiveProcessName: best.ProcessName,
                IsEtwActive: isEtwActive,
                IsGameActive: true,
                MaxFrameTimeMs: Math.Round(maxFrameTime, 1),
                FrameTimeJitterMs: Math.Round(jitter, 1),
                StutterCount: stutterCount,
                PacingState: pacingState,
                RecentFrameTimesMs: recentDeltas);
        }
    }

    private static double Percentile(IReadOnlyList<double> sorted, double quantile)
    {
        if (sorted.Count == 0)
        {
            return 0.0;
        }

        var index = Math.Clamp((int)Math.Ceiling(sorted.Count * quantile) - 1, 0, sorted.Count - 1);
        return sorted[index];
    }

    private ProcessFrameBuffer GetOrCreateBuffer(int processId, string processName)
    {
        if (!_buffers.TryGetValue(processId, out var buffer))
        {
            buffer = new ProcessFrameBuffer(processName);
            _buffers[processId] = buffer;
        }
        else if (!string.IsNullOrWhiteSpace(processName))
        {
            buffer.ProcessName = processName;
        }

        return buffer;
    }

    private void AppendSample(ProcessFrameBuffer buffer, double timestampMs, double? presentLatencyMs)
    {
        buffer.Samples.Add(new FrameSample(timestampMs, presentLatencyMs));
        PruneOldSamples(buffer, timestampMs);
    }

    private void PruneOldSamples(ProcessFrameBuffer buffer, double nowMs)
    {
        var cutoff = nowMs - _windowMs;
        while (buffer.Samples.Count > 0 && buffer.Samples[0].TimestampMs < cutoff)
        {
            buffer.Samples.RemoveAt(0);
        }
    }

    private sealed record FrameSample(double TimestampMs, double? PresentLatencyMs);

    private sealed class ProcessFrameBuffer(string processName)
    {
        public string ProcessName { get; set; } = processName;
        public double? PendingStartMs { get; set; }
        public List<FrameSample> Samples { get; } = [];
    }
}

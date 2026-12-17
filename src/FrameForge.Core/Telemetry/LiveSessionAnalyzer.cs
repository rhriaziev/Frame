using FrameForge.Core.Games;

namespace FrameForge.Core.Telemetry;

public enum LiveBottleneck
{
    Idle = 0,
    Analyzing = 1,
    Optimal = 2,
    GpuBound = 3,
    VramLimited = 4,
    ThermalThrottling = 5,
    CpuBound = 6,
    HeadroomAvailable = 7
}

public enum LiveTuneRecommendation
{
    None = 0,
    StepDownForFps = 1,
    CapVramAndShadows = 2,
    StepUpForQuality = 3
}

public sealed record LiveSessionReport(
    LiveBottleneck Bottleneck,
    LiveTuneRecommendation Recommendation,
    OptimizationGoal? SuggestedGoal,
    int SampleCount,
    double AverageFps,
    double AverageOnePercentLow,
    double AverageGpuLoad,
    double PeakGpuTempC,
    double PeakVramPercent,
    double AverageCpuLoad,
    int TotalStutters,
    string Summary);

public sealed class LiveSessionAnalyzer(int minSamples = 8, int maxWindow = 30)
{
    private readonly Queue<TelemetrySnapshot> _window = new();
    private readonly int _minSamples = Math.Max(1, minSamples);
    private readonly int _maxWindow = Math.Max(minSamples, maxWindow);

    public int SampleCount => _window.Count;

    public void Reset() => _window.Clear();

    public void AddSample(TelemetrySnapshot snapshot)
    {
        _window.Enqueue(snapshot);
        while (_window.Count > _maxWindow)
        {
            _window.Dequeue();
        }
    }

    public LiveSessionReport Evaluate(int targetFps, OptimizationGoal currentGoal)
    {
        if (_window.Count == 0)
        {
            return new LiveSessionReport(
                LiveBottleneck.Idle,
                LiveTuneRecommendation.None,
                null,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                "Waiting for active game telemetry...");
        }

        var samples = _window.ToArray();
        var fpsSamples = samples
            .Where(s => s.Frame.Fps is > 0.0)
            .Select(s => s.Frame.Fps!.Value)
            .ToArray();
        var lowSamples = samples
            .Where(s => s.Frame.OnePercentLowFps is > 0.0)
            .Select(s => s.Frame.OnePercentLowFps!.Value)
            .ToArray();

        var hasFps = fpsSamples.Length > 0;
        var avgFps = hasFps ? Math.Round(fpsSamples.Average(), 1) : 0.0;
        var avgLow = lowSamples.Length > 0 ? Math.Round(lowSamples.Average(), 1) : 0.0;
        var avgGpu = Math.Round(samples.Average(s => s.Gpu.LoadPercent), 1);
        var avgCpu = Math.Round(samples.Average(s => s.Cpu.LoadPercent), 1);
        var peakVram = Math.Round(samples.Max(s => s.Gpu.VramUsagePercent), 1);
        var tempSamples = samples
            .Where(s => s.Gpu.TemperatureC.HasValue)
            .Select(s => s.Gpu.TemperatureC!.Value)
            .ToArray();
        var peakTemp = tempSamples.Length > 0 ? Math.Round(tempSamples.Max(), 1) : 0.0;
        var totalStutters = samples.Sum(s => s.Frame.StutterCount);

        if (samples.Length < _minSamples)
        {
            return new LiveSessionReport(
                LiveBottleneck.Analyzing,
                LiveTuneRecommendation.None,
                null,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"Collecting session baseline ({samples.Length}/{_minSamples} samples)...");
        }

        if (peakTemp >= 84.0)
        {
            var nextGoal = StepDownGoal(currentGoal);
            return new LiveSessionReport(
                LiveBottleneck.ThermalThrottling,
                LiveTuneRecommendation.StepDownForFps,
                nextGoal,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"GPU reached {peakTemp:0.#}°C; reduce shader/shadow load to stabilize clocks.");
        }

        if (peakVram >= 92.0 && (totalStutters >= 2 || (hasFps && avgFps < targetFps * 0.92)))
        {
            var nextGoal = StepDownGoal(currentGoal);
            return new LiveSessionReport(
                LiveBottleneck.VramLimited,
                LiveTuneRecommendation.CapVramAndShadows,
                nextGoal,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"VRAM saturated at {peakVram:0.#}% with {totalStutters} stutters; lower textures & shadows.");
        }

        if (avgGpu >= 90.0 && ((hasFps && avgFps < targetFps * 0.88) || totalStutters >= 3))
        {
            var nextGoal = StepDownGoal(currentGoal);
            var fpsNote = hasFps ? $"{avgFps:0} fps avg vs {targetFps} target" : $"{totalStutters} stutters";
            return new LiveSessionReport(
                LiveBottleneck.GpuBound,
                LiveTuneRecommendation.StepDownForFps,
                nextGoal,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"GPU load {avgGpu:0.#}% ({fpsNote}); step down to {nextGoal} preset.");
        }

        if (avgCpu >= 85.0 && avgGpu <= 75.0 && hasFps && avgFps < targetFps * 0.88)
        {
            var nextGoal = StepDownGoal(currentGoal);
            return new LiveSessionReport(
                LiveBottleneck.CpuBound,
                LiveTuneRecommendation.StepDownForFps,
                nextGoal,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"CPU load high ({avgCpu:0.#}%) while GPU idle ({avgGpu:0.#}%); reduce draw/crowd density.");
        }

        if (hasFps &&
            avgFps >= targetFps * 1.25 &&
            avgGpu <= 74.0 &&
            peakTemp < 74.0 &&
            peakVram < 78.0 &&
            totalStutters == 0 &&
            currentGoal != OptimizationGoal.Quality)
        {
            var nextGoal = StepUpGoal(currentGoal);
            return new LiveSessionReport(
                LiveBottleneck.HeadroomAvailable,
                LiveTuneRecommendation.StepUpForQuality,
                nextGoal,
                samples.Length,
                avgFps,
                avgLow,
                avgGpu,
                peakTemp,
                peakVram,
                avgCpu,
                totalStutters,
                $"Headroom available ({avgFps:0} fps at {avgGpu:0.#}% GPU); safe to step up to {nextGoal}.");
        }

        var optimalSummary = hasFps
            ? $"Running smoothly at {avgFps:0} fps avg ({avgGpu:0.#}% GPU, {peakVram:0.#}% VRAM)."
            : $"Telemetry nominal ({avgGpu:0.#}% GPU, {peakVram:0.#}% VRAM, {avgCpu:0.#}% CPU).";

        return new LiveSessionReport(
            LiveBottleneck.Optimal,
            LiveTuneRecommendation.None,
            null,
            samples.Length,
            avgFps,
            avgLow,
            avgGpu,
            peakTemp,
            peakVram,
            avgCpu,
            totalStutters,
            optimalSummary);
    }

    private static OptimizationGoal StepDownGoal(OptimizationGoal current) => current switch
    {
        OptimizationGoal.Quality => OptimizationGoal.Balanced,
        _ => OptimizationGoal.Competitive
    };

    private static OptimizationGoal StepUpGoal(OptimizationGoal current) => current switch
    {
        OptimizationGoal.Competitive => OptimizationGoal.Balanced,
        _ => OptimizationGoal.Quality
    };
}
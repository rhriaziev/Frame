using FrameForge.Core.Games;
using FrameForge.Core.Telemetry;
using Xunit;

namespace FrameForge.Tests;

public sealed class LiveSessionAnalyzerTests
{
    [Fact]
    public void Evaluate_ReturnsAnalyzingUntilMinimumSamplesCollected()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 4; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 90, lowFps: 70, gpuLoad: 85, gpuTemp: 68, vramUsed: 5.0, vramTotal: 8.0, cpuLoad: 40, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Balanced);

        Assert.Equal(LiveBottleneck.Analyzing, report.Bottleneck);
        Assert.Equal(LiveTuneRecommendation.None, report.Recommendation);
        Assert.Null(report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_DetectsGpuBoundAndRecommendsStepDown()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 72, lowFps: 54, gpuLoad: 97, gpuTemp: 72, vramUsed: 5.5, vramTotal: 8.0, cpuLoad: 45, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Quality);

        Assert.Equal(LiveBottleneck.GpuBound, report.Bottleneck);
        Assert.Equal(LiveTuneRecommendation.StepDownForFps, report.Recommendation);
        Assert.Equal(OptimizationGoal.Balanced, report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_DetectsVramLimitedWithStutters()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 84, lowFps: 42, gpuLoad: 82, gpuTemp: 70, vramUsed: 7.6, vramTotal: 8.0, cpuLoad: 42, stutters: i < 3 ? 1 : 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Balanced);

        Assert.Equal(LiveBottleneck.VramLimited, report.Bottleneck);
        Assert.Equal(LiveTuneRecommendation.CapVramAndShadows, report.Recommendation);
        Assert.Equal(OptimizationGoal.Competitive, report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_DetectsThermalThrottlingAtHighTemperature()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 110, lowFps: 88, gpuLoad: 88, gpuTemp: 86, vramUsed: 5.0, vramTotal: 8.0, cpuLoad: 50, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Balanced);

        Assert.Equal(LiveBottleneck.ThermalThrottling, report.Bottleneck);
        Assert.Equal(OptimizationGoal.Competitive, report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_DetectsCpuBoundWhenCpuSaturatedAndGpuIdle()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 78, lowFps: 50, gpuLoad: 58, gpuTemp: 60, vramUsed: 4.5, vramTotal: 8.0, cpuLoad: 91, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Balanced);

        Assert.Equal(LiveBottleneck.CpuBound, report.Bottleneck);
        Assert.Equal(OptimizationGoal.Competitive, report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_DetectsHeadroomAvailableForQualityStepUp()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 172, lowFps: 145, gpuLoad: 62, gpuTemp: 61, vramUsed: 4.2, vramTotal: 8.0, cpuLoad: 38, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Competitive);

        Assert.Equal(LiveBottleneck.HeadroomAvailable, report.Bottleneck);
        Assert.Equal(LiveTuneRecommendation.StepUpForQuality, report.Recommendation);
        Assert.Equal(OptimizationGoal.Balanced, report.SuggestedGoal);
    }

    [Fact]
    public void Evaluate_ReturnsOptimalWhenRunningAtTargetWithoutBottlenecks()
    {
        var analyzer = new LiveSessionAnalyzer(minSamples: 8, maxWindow: 20);
        for (var i = 0; i < 8; i++)
        {
            analyzer.AddSample(CreateSnapshot(fps: 124, lowFps: 102, gpuLoad: 82, gpuTemp: 68, vramUsed: 5.5, vramTotal: 8.0, cpuLoad: 44, stutters: 0));
        }

        var report = analyzer.Evaluate(120, OptimizationGoal.Balanced);

        Assert.Equal(LiveBottleneck.Optimal, report.Bottleneck);
        Assert.Equal(LiveTuneRecommendation.None, report.Recommendation);
        Assert.Null(report.SuggestedGoal);
    }

    private static TelemetrySnapshot CreateSnapshot(
        double fps,
        double lowFps,
        double gpuLoad,
        double gpuTemp,
        double vramUsed,
        double vramTotal,
        double cpuLoad,
        int stutters) =>
        new(
            DateTime.UtcNow,
            new GpuTelemetry(gpuLoad, gpuTemp, vramUsed, vramTotal, 2400, 8000, 115, 45, "NVML"),
            new CpuTelemetry(cpuLoad, 4600, 62),
            new MemoryTelemetry(14.0, 32.0),
            new FrameTelemetry(fps, lowFps, 1000.0 / fps, 1.2, 0.2, "RDR2.exe", true, true, 14.0, 1.5, stutters, FramePacingState.Smooth));
}
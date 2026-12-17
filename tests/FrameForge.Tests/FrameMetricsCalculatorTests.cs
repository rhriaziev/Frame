using FrameForge.Core.Telemetry;
using Xunit;

namespace FrameForge.Tests;

public sealed class FrameMetricsCalculatorTests
{
    [Fact]
    public void GetSnapshot_ComputesFpsOnePercentLowAndLatency()
    {
        var calculator = new FrameMetricsCalculator(windowMs: 2000.0);

        for (var i = 0; i < 60; i++)
        {
            var startMs = 1000.0 + i * 10.0;
            calculator.RecordPresentStart(4242, "RDR2", startMs);
            calculator.RecordPresentStop(4242, startMs + 1.5);
        }

        var snapshot = calculator.GetSnapshot(1600.0, 0.25, isEtwActive: true, includeDesktop: false);

        Assert.True(snapshot.IsGameActive);
        Assert.Equal("RDR2", snapshot.ActiveProcessName);
        Assert.NotNull(snapshot.Fps);
        Assert.InRange(snapshot.Fps.Value, 98.0, 102.0);
        Assert.InRange(snapshot.OnePercentLowFps!.Value, 95.0, 102.0);
        Assert.InRange(snapshot.FrameTimeMs!.Value, 9.5, 10.5);
        Assert.InRange(snapshot.PresentLatencyMs!.Value, 1.4, 1.6);
        Assert.Equal(FramePacingState.Smooth, snapshot.PacingState);
        Assert.Equal(0, snapshot.StutterCount);
        Assert.NotNull(snapshot.RecentFrameTimesMs);
        Assert.Equal(59, snapshot.RecentFrameTimesMs.Count);
    }

    [Fact]
    public void GetSnapshot_DetectsStutterSpike()
    {
        var calculator = new FrameMetricsCalculator(windowMs: 2000.0);
        var t = 1000.0;
        calculator.RecordFrame(4242, "RDR2", t, 1.2);

        for (var i = 0; i < 30; i++)
        {
            t += i == 15 ? 36.0 : 16.6;
            calculator.RecordFrame(4242, "RDR2", t, 1.2);
        }

        var snapshot = calculator.GetSnapshot(t + 10.0, 0.2, isEtwActive: true, includeDesktop: false);

        Assert.Equal(FramePacingState.Stutter, snapshot.PacingState);
        Assert.True(snapshot.StutterCount >= 1);
        Assert.NotNull(snapshot.MaxFrameTimeMs);
        Assert.InRange(snapshot.MaxFrameTimeMs.Value, 35.0, 37.0);
        Assert.NotNull(snapshot.FrameTimeJitterMs);
    }

    [Fact]
    public void GetSnapshot_DetectsFreezeSpike()
    {
        var calculator = new FrameMetricsCalculator(windowMs: 2000.0);
        var t = 1000.0;
        calculator.RecordFrame(4242, "RDR2", t, 1.2);

        for (var i = 0; i < 20; i++)
        {
            t += i == 10 ? 72.0 : 16.6;
            calculator.RecordFrame(4242, "RDR2", t, 1.2);
        }

        var snapshot = calculator.GetSnapshot(t + 10.0, 0.2, isEtwActive: true, includeDesktop: false);

        Assert.Equal(FramePacingState.Freeze, snapshot.PacingState);
        Assert.True(snapshot.StutterCount >= 1);
        Assert.True(snapshot.MaxFrameTimeMs >= 60.0);
    }

    [Fact]
    public void GetSnapshot_IgnoresDesktopProcessesUnlessRequested()
    {
        var calculator = new FrameMetricsCalculator(windowMs: 1500.0);
        calculator.RecordFrame(100, "dwm", 1000.0, 0.5);
        calculator.RecordFrame(100, "dwm", 1016.6, 0.5);
        calculator.RecordFrame(100, "dwm", 1033.3, 0.5);

        var gameOnly = calculator.GetSnapshot(1100.0, 0.2, isEtwActive: true, includeDesktop: false);
        var withDesktop = calculator.GetSnapshot(1100.0, 0.2, isEtwActive: true, includeDesktop: true);

        Assert.False(gameOnly.IsGameActive);
        Assert.Null(gameOnly.Fps);
        Assert.True(withDesktop.IsGameActive);
        Assert.Equal("dwm", withDesktop.ActiveProcessName);
        Assert.InRange(withDesktop.Fps!.Value, 58.0, 62.0);
    }

    [Fact]
    public void GetSnapshot_ExpiresStaleFramesOutsideWindow()
    {
        var calculator = new FrameMetricsCalculator(windowMs: 500.0);
        calculator.RecordFrame(500, "RustClient", 100.0);
        calculator.RecordFrame(500, "RustClient", 116.0);

        var stale = calculator.GetSnapshot(900.0, 0.2, isEtwActive: true, includeDesktop: false);

        Assert.False(stale.IsGameActive);
        Assert.Null(stale.Fps);
    }
}

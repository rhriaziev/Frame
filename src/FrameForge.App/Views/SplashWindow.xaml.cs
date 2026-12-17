using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using FrameForge.App.Services;

namespace FrameForge.App.Views;

public partial class SplashWindow : Window
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private TaskCompletionSource<bool>? _completeTcs;
    private double _targetProgress = 0.06;
    private double _displayedProgress = 0.06;
    private double _lastFrameMs;
    private bool _isPreviewMode;

    public SplashWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowAppearance.ApplyDarkTitleBar(this);
        Loaded += (_, _) =>
        {
            _lastFrameMs = _clock.Elapsed.TotalMilliseconds;
            CompositionTarget.Rendering += OnRenderFrame;
        };
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering -= OnRenderFrame;
            _completeTcs?.TrySetResult(true);
        };
    }

    public void SetProgress(double progress, string statusText)
    {
        _targetProgress = Math.Clamp(progress, _targetProgress, 1.0);
        SplashStatusText.Text = statusText;
    }

    public void SetPreviewProgress(double progress, string statusText)
    {
        _isPreviewMode = true;
        CompositionTarget.Rendering -= OnRenderFrame;
        var clamped = Math.Clamp(progress, 0.0, 1.0);
        _targetProgress = clamped;
        _displayedProgress = clamped;
        ProgressScale.ScaleX = clamped;
        SplashStatusText.Text = statusText;
    }

    public async Task WaitUntilProgressVisualCompleteAsync()
    {
        _targetProgress = 1.0;
        if (_displayedProgress < 0.99)
        {
            _completeTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            await _completeTcs.Task;
        }

        await Task.Delay(120);
    }

    private void OnRenderFrame(object? sender, EventArgs e)
    {
        if (_isPreviewMode)
        {
            return;
        }

        var nowMs = _clock.Elapsed.TotalMilliseconds;
        var dt = Math.Clamp((nowMs - _lastFrameMs) / 1000.0, 0.0, 0.05);
        _lastFrameMs = nowMs;

        var smoothing = 1.0 - Math.Exp(-dt * 11.0);
        _displayedProgress += (_targetProgress - _displayedProgress) * smoothing;

        if (_targetProgress >= 1.0 && _displayedProgress >= 0.992)
        {
            _displayedProgress = 1.0;
            ProgressScale.ScaleX = 1.0;
            _completeTcs?.TrySetResult(true);
            return;
        }

        ProgressScale.ScaleX = _displayedProgress;
    }
}

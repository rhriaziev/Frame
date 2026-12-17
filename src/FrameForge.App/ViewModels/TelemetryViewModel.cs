using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FrameForge.App.Services;
using FrameForge.Core.Telemetry;

namespace FrameForge.App.ViewModels;

public sealed partial class TelemetryViewModel : ObservableObject, IDisposable
{
    private const int HistoryCapacity = 48;

    private readonly ITelemetryService _telemetryService;
    private readonly IHudSettingsStore? _settingsStore;
    private readonly AppStrings _strings;
    private readonly DispatcherTimer _timer;
    private readonly List<double> _gpuLoadPoints = [];
    private readonly List<double> _gpuTempPoints = [];
    private readonly List<double> _cpuLoadPoints = [];
    private readonly List<double> _fpsPoints = [];
    private readonly bool _isLoadingSettings;
    private TelemetrySnapshot? _lastSnapshot;

    public AppStrings Loc => _strings;

    [ObservableProperty]
    private bool _isPaused;

    [ObservableProperty]
    private int _intervalMs = 1000;

    [ObservableProperty]
    private bool _includeDesktopFrames;

    [ObservableProperty]
    private bool _isHudOpen;

    [ObservableProperty]
    private HudLayoutMode _hudLayout = HudLayoutMode.Inline;

    [ObservableProperty]
    private HudAnchor _hudAnchor = HudAnchor.TopLeft;

    [ObservableProperty]
    private bool _showFps = true;

    [ObservableProperty]
    private bool _showOnePercentLow = true;

    [ObservableProperty]
    private bool _showFrameTime = true;

    [ObservableProperty]
    private bool _showLatency = true;

    [ObservableProperty]
    private bool _showFrameTimeGraph = true;

    [ObservableProperty]
    private bool _showGpu = true;

    [ObservableProperty]
    private bool _showVram;

    [ObservableProperty]
    private bool _showCpu = true;

    [ObservableProperty]
    private bool _showRam = true;

    [ObservableProperty]
    private double _hudOpacity = 0.65;

    [ObservableProperty]
    private double _hudScale = 1.0;

    [ObservableProperty]
    private bool _isHudClickThrough;

    [ObservableProperty]
    private bool _isHudPinned;

    [ObservableProperty]
    private double _hudWindowLeft = 28.0;

    [ObservableProperty]
    private double _hudWindowTop = 28.0;

    [ObservableProperty]
    private string _fpsDisplay = "Idle";

    [ObservableProperty]
    private string _onePercentLowDisplay = "—";

    [ObservableProperty]
    private string _frameTimeDisplay = "—";

    [ObservableProperty]
    private string _maxFrameTimeDisplay = "—";

    [ObservableProperty]
    private string _jitterDisplay = "—";

    [ObservableProperty]
    private string _stutterCountDisplay = "0";

    [ObservableProperty]
    private string _pacingStatusText = "Idle";

    [ObservableProperty]
    private int _pacingSeverity;

    [ObservableProperty]
    private string _presentLatencyDisplay = "—";

    [ObservableProperty]
    private string _systemLatencyDisplay = "0.2 ms";

    [ObservableProperty]
    private string _activeProcessDisplay = "Waiting for 3D app";

    [ObservableProperty]
    private string _etwStatusText = "ETW Ready";

    [ObservableProperty]
    private bool _isEtwActive;

    [ObservableProperty]
    private bool _isGameActive;

    [ObservableProperty]
    private double _gpuLoadPercent;

    [ObservableProperty]
    private string _gpuLoadDisplay = "0%";

    [ObservableProperty]
    private string _gpuTempDisplay = "—";

    [ObservableProperty]
    private int _gpuTempLevel;

    [ObservableProperty]
    private string _vramDisplay = "0.0 / 0.0 GB";

    [ObservableProperty]
    private double _vramUsagePercent;

    [ObservableProperty]
    private string _gpuClockDisplay = "—";

    [ObservableProperty]
    private string _gpuMemClockDisplay = "—";

    [ObservableProperty]
    private string _gpuPowerDisplay = "—";

    [ObservableProperty]
    private string _gpuFanDisplay = "—";

    [ObservableProperty]
    private string _gpuSubDetailsDisplay = "—";

    [ObservableProperty]
    private string _gpuSource = "NVML";

    [ObservableProperty]
    private double _cpuLoadPercent;

    [ObservableProperty]
    private string _cpuLoadDisplay = "0%";

    [ObservableProperty]
    private string _cpuClockDisplay = "—";

    [ObservableProperty]
    private string _cpuTempDisplay = "—";

    [ObservableProperty]
    private string _ramUsageDisplay = "0.0 / 0.0 GB";

    [ObservableProperty]
    private double _ramUsagePercent;

    [ObservableProperty]
    private string _ramPercentDisplay = "0%";

    [ObservableProperty]
    private string _sidebarTelemetrySummary = "GPU — · CPU —";

    [ObservableProperty]
    private string _hudGpuCompact = "0% · —";

    [ObservableProperty]
    private string _hudVramCompact = "0.0 GB";

    [ObservableProperty]
    private string _hudCpuCompact = "0%";

    [ObservableProperty]
    private string _hudRamCompact = "0 GB";

    [ObservableProperty]
    private IReadOnlyList<double> _gpuLoadHistory = Array.Empty<double>();

    [ObservableProperty]
    private IReadOnlyList<double> _gpuTempHistory = Array.Empty<double>();

    [ObservableProperty]
    private IReadOnlyList<double> _cpuLoadHistory = Array.Empty<double>();

    [ObservableProperty]
    private IReadOnlyList<double> _fpsHistory = Array.Empty<double>();

    [ObservableProperty]
    private IReadOnlyList<double> _frameTimeCurve = Array.Empty<double>();

    public event Action<bool>? HudVisibilityChanged;
    public event Action<bool>? HudClickThroughChanged;
    public event Action<HudAnchor>? HudAnchorChanged;
    public event Action<TelemetrySnapshot>? SnapshotApplied;

    public bool IsInlineLayout => HudLayout == HudLayoutMode.Inline;
    public bool IsListLayout => HudLayout == HudLayoutMode.List;
    public bool IsMinimalLayout => HudLayout == HudLayoutMode.Minimal;
    public bool IsAnchorTopLeft => HudAnchor == HudAnchor.TopLeft;
    public bool IsAnchorTopCenter => HudAnchor == HudAnchor.TopCenter;
    public bool IsAnchorTopRight => HudAnchor == HudAnchor.TopRight;
    public bool IsAnchorBottomLeft => HudAnchor == HudAnchor.BottomLeft;
    public bool IsAnchorBottomCenter => HudAnchor == HudAnchor.BottomCenter;
    public bool IsAnchorBottomRight => HudAnchor == HudAnchor.BottomRight;
    public bool IsAnchorFree => HudAnchor == HudAnchor.Free;
    public string HudOpacityPercentDisplay => $"{Math.Round(HudOpacity * 100)}%";
    public string HudScalePercentDisplay => $"{Math.Round(HudScale * 100)}%";

    public TelemetryViewModel(ITelemetryService telemetryService, IHudSettingsStore? settingsStore = null, AppStrings? strings = null)
    {
        _telemetryService = telemetryService;
        _settingsStore = settingsStore;
        _strings = strings ?? new AppStrings();

        _isLoadingSettings = true;
        var saved = _settingsStore?.Load() ?? new HudSettings();
        _strings.SetLanguage(saved.Language);
        HudLayout = saved.Layout;
        HudAnchor = Enum.IsDefined(saved.Anchor) ? saved.Anchor : HudAnchor.TopLeft;
        ShowFps = saved.ShowFps;
        ShowOnePercentLow = saved.ShowOnePercentLow;
        ShowFrameTime = saved.ShowFrameTime;
        ShowLatency = saved.ShowLatency;
        ShowFrameTimeGraph = saved.ShowFrameTimeGraph;
        ShowGpu = saved.ShowGpu;
        ShowVram = saved.ShowVram;
        ShowCpu = saved.ShowCpu;
        ShowRam = saved.ShowRam;
        HudOpacity = Math.Clamp(saved.BackgroundOpacity, 0.0, 0.92);
        HudScale = Math.Clamp(saved.Scale, 0.75, 2.0);
        IsHudClickThrough = saved.ClickThrough;
        IsHudPinned = saved.IsPinned;
        HudWindowLeft = saved.WindowLeft;
        HudWindowTop = saved.WindowTop;
        _isLoadingSettings = false;

        _strings.LanguageChanged += (_, _) =>
        {
            RefreshDynamicStrings();
            SaveHudSettings();
        };
        RefreshDynamicStrings();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_intervalMs)
        };
        _timer.Tick += (_, _) => SampleNow();
    }

    partial void OnHudLayoutChanged(HudLayoutMode value)
    {
        OnPropertyChanged(nameof(IsInlineLayout));
        OnPropertyChanged(nameof(IsListLayout));
        OnPropertyChanged(nameof(IsMinimalLayout));
        SaveHudSettings();
    }

    partial void OnHudAnchorChanged(HudAnchor value)
    {
        OnPropertyChanged(nameof(IsAnchorTopLeft));
        OnPropertyChanged(nameof(IsAnchorTopCenter));
        OnPropertyChanged(nameof(IsAnchorTopRight));
        OnPropertyChanged(nameof(IsAnchorBottomLeft));
        OnPropertyChanged(nameof(IsAnchorBottomCenter));
        OnPropertyChanged(nameof(IsAnchorBottomRight));
        OnPropertyChanged(nameof(IsAnchorFree));
        HudAnchorChanged?.Invoke(value);
        SaveHudSettings();
    }

    partial void OnShowFpsChanged(bool value) => SaveHudSettings();
    partial void OnShowOnePercentLowChanged(bool value) => SaveHudSettings();
    partial void OnShowFrameTimeChanged(bool value) => SaveHudSettings();
    partial void OnShowLatencyChanged(bool value) => SaveHudSettings();
    partial void OnShowFrameTimeGraphChanged(bool value) => SaveHudSettings();
    partial void OnShowGpuChanged(bool value) => SaveHudSettings();
    partial void OnShowVramChanged(bool value) => SaveHudSettings();
    partial void OnShowCpuChanged(bool value) => SaveHudSettings();
    partial void OnShowRamChanged(bool value) => SaveHudSettings();

    partial void OnHudOpacityChanged(double value)
    {
        OnPropertyChanged(nameof(HudOpacityPercentDisplay));
        SaveHudSettings();
    }

    partial void OnHudScaleChanged(double value)
    {
        OnPropertyChanged(nameof(HudScalePercentDisplay));
        SaveHudSettings();
    }

    partial void OnIsHudClickThroughChanged(bool value)
    {
        HudClickThroughChanged?.Invoke(value);
        SaveHudSettings();
    }

    partial void OnIsHudPinnedChanged(bool value) => SaveHudSettings();

    public void Start()
    {
        _telemetryService.Start();
        SampleNow();
        _timer.Start();
    }

    public async Task StartAsync()
    {
        var snapshot = await Task.Run(() =>
        {
            _telemetryService.Start();
            return _telemetryService.Sample(IncludeDesktopFrames);
        });

        ApplySnapshot(snapshot);
        _timer.Start();
    }

    public void SampleNow()
    {
        var snapshot = _telemetryService.Sample(IncludeDesktopFrames);
        ApplySnapshot(snapshot);
    }

    public void ApplySnapshot(TelemetrySnapshot snapshot)
    {
        _lastSnapshot = snapshot;
        GpuLoadPercent = snapshot.Gpu.LoadPercent;
        GpuLoadDisplay = $"{snapshot.Gpu.LoadPercent:0}%";
        GpuTempDisplay = snapshot.Gpu.TemperatureC.HasValue ? $"{snapshot.Gpu.TemperatureC.Value:0}°C" : "—";
        GpuTempLevel = snapshot.Gpu.TemperatureC switch
        {
            >= 80.0 => 2,
            >= 68.0 => 1,
            _ => 0
        };
        VramDisplay = $"{snapshot.Gpu.VramUsedGb:0.0} / {snapshot.Gpu.VramTotalGb:0.0} GB";
        VramUsagePercent = snapshot.Gpu.VramUsagePercent;
        GpuClockDisplay = snapshot.Gpu.CoreClockMhz.HasValue ? $"{snapshot.Gpu.CoreClockMhz.Value} MHz" : "—";
        GpuMemClockDisplay = snapshot.Gpu.MemoryClockMhz.HasValue ? $"{snapshot.Gpu.MemoryClockMhz.Value} MHz" : "—";
        GpuPowerDisplay = snapshot.Gpu.PowerWatts.HasValue ? $"{snapshot.Gpu.PowerWatts.Value:0.0} W" : "—";
        GpuFanDisplay = snapshot.Gpu.FanSpeedPercent.HasValue ? $"{snapshot.Gpu.FanSpeedPercent.Value}%" : "—";

        var detailParts = new List<string>();
        if (snapshot.Gpu.PowerWatts.HasValue)
        {
            detailParts.Add($"{snapshot.Gpu.PowerWatts.Value:0.0} W");
        }

        if (snapshot.Gpu.MemoryClockMhz.HasValue)
        {
            detailParts.Add($"Mem {snapshot.Gpu.MemoryClockMhz.Value} MHz");
        }

        GpuSubDetailsDisplay = detailParts.Count > 0 ? string.Join(" · ", detailParts) : "—";
        GpuSource = snapshot.Gpu.Source;

        CpuLoadPercent = snapshot.Cpu.LoadPercent;
        CpuLoadDisplay = $"{snapshot.Cpu.LoadPercent:0}%";
        CpuClockDisplay = snapshot.Cpu.EffectiveClockMhz.HasValue ? $"{snapshot.Cpu.EffectiveClockMhz.Value} MHz" : "—";
        CpuTempDisplay = snapshot.Cpu.TemperatureC.HasValue ? $"{snapshot.Cpu.TemperatureC.Value:0}°C" : "—";

        RamUsageDisplay = $"{snapshot.Memory.UsedGb:0.0} / {snapshot.Memory.TotalGb:0.0} GB";
        RamUsagePercent = snapshot.Memory.UsagePercent;
        RamPercentDisplay = $"{snapshot.Memory.UsagePercent:0}%";

        IsEtwActive = snapshot.Frame.IsEtwActive;
        IsGameActive = snapshot.Frame.IsGameActive;
        EtwStatusText = _strings.GetTelemetryEtwStatus(snapshot.Frame.IsEtwActive);
        SystemLatencyDisplay = $"{snapshot.Frame.SystemLatencyMs:0.0} ms";

        if (snapshot.Frame.IsGameActive && snapshot.Frame.Fps.HasValue)
        {
            FpsDisplay = $"{snapshot.Frame.Fps.Value:0}";
            OnePercentLowDisplay = snapshot.Frame.OnePercentLowFps.HasValue ? $"{snapshot.Frame.OnePercentLowFps.Value:0}" : "—";
            FrameTimeDisplay = snapshot.Frame.FrameTimeMs.HasValue ? $"{snapshot.Frame.FrameTimeMs.Value:0.0} ms" : "—";
            MaxFrameTimeDisplay = snapshot.Frame.MaxFrameTimeMs.HasValue ? $"{snapshot.Frame.MaxFrameTimeMs.Value:0.0} ms" : "—";
            JitterDisplay = snapshot.Frame.FrameTimeJitterMs.HasValue ? $"{snapshot.Frame.FrameTimeJitterMs.Value:0.0} ms" : "—";
            StutterCountDisplay = snapshot.Frame.StutterCount.ToString();
            PresentLatencyDisplay = snapshot.Frame.PresentLatencyMs.HasValue
                ? $"{snapshot.Frame.PresentLatencyMs.Value:0.0} ms"
                : SystemLatencyDisplay;

            PacingSeverity = (int)snapshot.Frame.PacingState;
            PacingStatusText = _strings.GetPacingStatus(snapshot.Frame.PacingState);
            ActiveProcessDisplay = snapshot.Frame.ActiveProcessName;

            if (snapshot.Frame.RecentFrameTimesMs is { Count: >= 2 } recent)
            {
                FrameTimeCurve = recent;
            }
        }
        else
        {
            FpsDisplay = _strings.GetFpsIdle(snapshot.Frame.IsEtwActive);
            OnePercentLowDisplay = "—";
            FrameTimeDisplay = "—";
            MaxFrameTimeDisplay = "—";
            JitterDisplay = "—";
            StutterCountDisplay = "0";
            PresentLatencyDisplay = SystemLatencyDisplay;
            PacingSeverity = 0;
            PacingStatusText = _strings.GetPacingStatus(FramePacingState.Idle);
            ActiveProcessDisplay = _strings.GetTelemetryWaiting3d(snapshot.Frame.IsEtwActive);
            FrameTimeCurve = Array.Empty<double>();
        }

        var tempSummary = snapshot.Gpu.TemperatureC.HasValue ? $"{snapshot.Gpu.TemperatureC.Value:0}°C · " : string.Empty;
        SidebarTelemetrySummary = snapshot.Frame.IsGameActive && snapshot.Frame.Fps.HasValue
            ? $"{snapshot.Frame.Fps.Value:0} FPS · {tempSummary}GPU {snapshot.Gpu.LoadPercent:0}%"
            : $"GPU {tempSummary}{snapshot.Gpu.LoadPercent:0}% · CPU {snapshot.Cpu.LoadPercent:0}%";

        HudGpuCompact = snapshot.Gpu.TemperatureC.HasValue
            ? $"{snapshot.Gpu.LoadPercent:0}% · {snapshot.Gpu.TemperatureC.Value:0}°C"
            : $"{snapshot.Gpu.LoadPercent:0}%";
        HudVramCompact = $"{snapshot.Gpu.VramUsedGb:0.0}/{snapshot.Gpu.VramTotalGb:0.0} GB";
        HudCpuCompact = $"{snapshot.Cpu.LoadPercent:0}%";
        HudRamCompact = $"{snapshot.Memory.UsedGb:0.0} GB";

        AppendPoint(_gpuLoadPoints, snapshot.Gpu.LoadPercent);
        AppendPoint(_gpuTempPoints, snapshot.Gpu.TemperatureC ?? 0.0);
        AppendPoint(_cpuLoadPoints, snapshot.Cpu.LoadPercent);
        AppendPoint(_fpsPoints, snapshot.Frame.IsEtwActive ? (snapshot.Frame.Fps ?? 0.0) : 0.0);

        GpuLoadHistory = [.. _gpuLoadPoints];
        GpuTempHistory = [.. _gpuTempPoints];
        CpuLoadHistory = [.. _cpuLoadPoints];
        FpsHistory = [.. _fpsPoints];

        SnapshotApplied?.Invoke(snapshot);
    }

    public void SetHudVisible(bool visible)
    {
        if (IsHudOpen == visible)
        {
            return;
        }

        IsHudOpen = visible;
        HudVisibilityChanged?.Invoke(visible);
    }

    public void UpdateHudPosition(double left, double top, bool switchToFree = false)
    {
        if (double.IsNaN(left) || double.IsNaN(top))
        {
            return;
        }

        HudWindowLeft = Math.Round(left);
        HudWindowTop = Math.Round(top);
        if (switchToFree && HudAnchor != HudAnchor.Free)
        {
            HudAnchor = HudAnchor.Free;
            return;
        }

        SaveHudSettings();
    }

    [RelayCommand]
    private void SetHudAnchor(string anchorName)
    {
        if (!Enum.TryParse<HudAnchor>(anchorName, ignoreCase: true, out var parsed))
        {
            return;
        }

        if (HudAnchor == parsed)
        {
            HudAnchorChanged?.Invoke(parsed);
        }
        else
        {
            HudAnchor = parsed;
        }
    }

    [RelayCommand]
    private void SetHudLayout(string mode)
    {
        if (Enum.TryParse<HudLayoutMode>(mode, ignoreCase: true, out var parsed))
        {
            HudLayout = parsed;
        }
    }

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;
        if (IsPaused)
        {
            _timer.Stop();
        }
        else
        {
            SampleNow();
            _timer.Start();
        }
    }

    [RelayCommand]
    private void SetInterval(string msValue)
    {
        if (int.TryParse(msValue, out var ms) && ms is >= 250 and <= 5000)
        {
            IntervalMs = ms;
            _timer.Interval = TimeSpan.FromMilliseconds(ms);
        }
    }

    [RelayCommand]
    private void ToggleHud()
    {
        IsHudOpen = !IsHudOpen;
        HudVisibilityChanged?.Invoke(IsHudOpen);
    }

    [RelayCommand]
    private void ToggleHudPin() => IsHudPinned = !IsHudPinned;

    public void AdjustHudScale(double delta)
    {
        HudScale = Math.Round(Math.Clamp(HudScale + delta, 0.75, 2.0), 2);
    }

    [RelayCommand]
    private void AdjustHudScaleBy(string deltaText)
    {
        if (double.TryParse(deltaText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var delta))
        {
            AdjustHudScale(delta);
        }
    }

    [RelayCommand]
    private void ResetHudScale() => HudScale = 1.0;

    [RelayCommand]
    private void RestartElevated()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas"
            });
            Application.Current?.Shutdown();
        }
        catch
        {
        }
    }

    public void NotifyHudClosed() => IsHudOpen = false;

    public void Dispose()
    {
        _timer.Stop();
        _telemetryService.Dispose();
    }

    private void RefreshDynamicStrings()
    {
        if (_lastSnapshot is null)
        {
            FpsDisplay = _strings.GetFpsIdle(false);
            PacingStatusText = _strings.GetPacingStatus(FramePacingState.Idle);
            ActiveProcessDisplay = _strings.GetTelemetryWaiting3d(false);
            EtwStatusText = _strings.GetTelemetryEtwStatus(false);
            return;
        }

        EtwStatusText = _strings.GetTelemetryEtwStatus(_lastSnapshot.Frame.IsEtwActive);
        if (_lastSnapshot.Frame.IsGameActive && _lastSnapshot.Frame.Fps.HasValue)
        {
            PacingStatusText = _strings.GetPacingStatus(_lastSnapshot.Frame.PacingState);
            ActiveProcessDisplay = _lastSnapshot.Frame.ActiveProcessName;
        }
        else
        {
            FpsDisplay = _strings.GetFpsIdle(_lastSnapshot.Frame.IsEtwActive);
            PacingStatusText = _strings.GetPacingStatus(FramePacingState.Idle);
            ActiveProcessDisplay = _strings.GetTelemetryWaiting3d(_lastSnapshot.Frame.IsEtwActive);
        }
    }

    private void SaveHudSettings()
    {
        if (_isLoadingSettings || _settingsStore is null)
        {
            return;
        }

        _settingsStore.Save(new HudSettings(
            Layout: HudLayout,
            ShowFps: ShowFps,
            ShowOnePercentLow: ShowOnePercentLow,
            ShowFrameTime: ShowFrameTime,
            ShowLatency: ShowLatency,
            ShowFrameTimeGraph: ShowFrameTimeGraph,
            ShowGpu: ShowGpu,
            ShowVram: ShowVram,
            ShowCpu: ShowCpu,
            ShowRam: ShowRam,
            BackgroundOpacity: Math.Round(HudOpacity, 2),
            ClickThrough: IsHudClickThrough,
            WindowLeft: HudWindowLeft,
            WindowTop: HudWindowTop,
            Anchor: HudAnchor,
            IsPinned: IsHudPinned,
            Scale: Math.Round(HudScale, 2),
            Language: _strings.Language));
    }

    private static void AppendPoint(List<double> list, double value)
    {
        list.Add(value);
        if (list.Count > HistoryCapacity)
        {
            list.RemoveAt(0);
        }
    }
}

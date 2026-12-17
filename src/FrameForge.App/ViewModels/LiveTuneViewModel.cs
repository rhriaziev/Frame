using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FrameForge.App.Services;
using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Telemetry;

namespace FrameForge.App.ViewModels;

public sealed partial class LiveTuneViewModel : ObservableObject
{
    private const int MaxLogLines = 80;

    private readonly IProcessMonitor? _processMonitor;
    private readonly IOptimizationEngine _optimizationEngine;
    private readonly IOptimizationApplier _optimizationApplier;
    private readonly IBackupService _backupService;
    private readonly Action<bool> _setHudVisible;
    private readonly AppStrings _strings;
    private readonly LiveSessionAnalyzer _analyzer = new(minSamples: 8, maxWindow: 30);

    private string? _activeGameId;
    private GameItemViewModel? _activeGameItem;
    private OptimizationGoal _activeGoal = OptimizationGoal.Balanced;
    private OptimizationPlan? _pendingPlan;
    private OptimizationPlan? _queuedExitPlan;
    private GameItemViewModel? _queuedExitGame;
    private bool _sessionTuned;
    private TelemetrySnapshot? _lastSnapshot;
    private HardwareProfile? _lastHardware;
    private HardwareEvaluation? _lastEvaluation;
    private LiveSessionReport? _lastReport;
    private string _stageKey = "NONE";
    private OptimizationGoal _stageGoal = OptimizationGoal.Balanced;
    private int _stageCount;
    private string _pendingBadgeKey = "IDLE";

    public AppStrings Loc => _strings;

    [ObservableProperty]
    private bool _isAutoWatchEnabled = true;

    [ObservableProperty]
    private bool _autoApplyOnExit = true;

    [ObservableProperty]
    private bool _autoApplyImmediately;

    [ObservableProperty]
    private bool _autoShowHudInGame;

    [ObservableProperty]
    private int _targetFps = 120;

    [ObservableProperty]
    private string _activeGameName = "None";

    [ObservableProperty]
    private string _activeProcessText = "idle";

    [ObservableProperty]
    private bool _isGameRunning;

    [ObservableProperty]
    private string _bottleneckLabel = "Idle";

    [ObservableProperty]
    private int _bottleneckSeverity;

    [ObservableProperty]
    private string _sessionSummary = "Waiting for a supported game process...";

    [ObservableProperty]
    private string _sessionAvgFpsDisplay = "—";

    [ObservableProperty]
    private string _sessionLowFpsDisplay = "—";

    [ObservableProperty]
    private string _sessionGpuAvgDisplay = "—";

    [ObservableProperty]
    private string _sessionVramPeakDisplay = "—";

    [ObservableProperty]
    private string _sessionTempPeakDisplay = "—";

    [ObservableProperty]
    private string _sessionStuttersDisplay = "0";

    [ObservableProperty]
    private string _sessionSamplesDisplay = "0/8";

    [ObservableProperty]
    private string _recommendedActionText = "No adjustment needed";

    [ObservableProperty]
    private bool _hasPendingAdjustment;

    [ObservableProperty]
    private string _pendingStatusBadge = "[IDLE]";

    [ObservableProperty]
    private string _topBarSessionBadge = "[IDLE]";

    [ObservableProperty]
    private string _sessionGoalLabel = "Auto";

    public ObservableCollection<string> EventLog { get; } = [];

    public event Action<string, string, bool>? SettingsApplied;

    public LiveTuneViewModel(
        IProcessMonitor? processMonitor,
        IOptimizationEngine optimizationEngine,
        IOptimizationApplier optimizationApplier,
        IBackupService backupService,
        Action<bool> setHudVisible,
        AppStrings? strings = null)
    {
        _processMonitor = processMonitor;
        _optimizationEngine = optimizationEngine;
        _optimizationApplier = optimizationApplier;
        _backupService = backupService;
        _setHudVisible = setHudVisible;
        _strings = strings ?? new AppStrings();
        _strings.LanguageChanged += (_, _) => RefreshLocalizedTexts();

        RefreshLocalizedTexts();
        AppendLog("[init] watcher active · zero memory injection · exit-safe config tuning");
    }

    partial void OnAutoApplyOnExitChanged(bool value)
    {
        if (AutoApplyImmediately == value)
        {
            AutoApplyImmediately = !value;
        }
    }

    partial void OnAutoApplyImmediatelyChanged(bool value)
    {
        if (AutoApplyOnExit == value)
        {
            AutoApplyOnExit = !value;
        }
    }

    partial void OnTargetFpsChanged(int value)
    {
        if (IsGameRunning && _lastSnapshot is not null)
        {
            var report = _analyzer.Evaluate(value, _activeGoal);
            ApplyReportToUi(report);
        }
    }

    public void ProcessTelemetryTick(
        TelemetrySnapshot snapshot,
        IReadOnlyList<GameItemViewModel> games,
        HardwareProfile? hw,
        HardwareEvaluation? eval)
    {
        _lastSnapshot = snapshot;
        _lastHardware = hw;
        _lastEvaluation = eval;

        var profiles = games.Select(g => g.Model.Profile).ToList();
        var match = _processMonitor?.FindRunningGame(profiles);

        if (match is null && snapshot.Frame.IsGameActive && !string.IsNullOrWhiteSpace(snapshot.Frame.ActiveProcessName))
        {
            var procStem = NormalizeProcName(snapshot.Frame.ActiveProcessName);
            var fallback = profiles.FirstOrDefault(p =>
                p.ProcessNames is not null &&
                p.ProcessNames.Any(n => string.Equals(NormalizeProcName(n), procStem, StringComparison.OrdinalIgnoreCase)));
            if (fallback is not null)
            {
                match = new RunningGameMatch(fallback.Id, procStem, 0);
            }
        }

        if (match is null)
        {
            if (_activeGameId is not null)
            {
                HandleGameExit();
            }

            return;
        }

        if (!string.Equals(match.GameId, _activeGameId, StringComparison.OrdinalIgnoreCase))
        {
            if (_activeGameId is not null)
            {
                HandleGameExit();
            }

            var gameItem = games.FirstOrDefault(g => string.Equals(g.Id, match.GameId, StringComparison.OrdinalIgnoreCase));
            if (gameItem is not null)
            {
                HandleGameLaunch(gameItem, match, hw, eval);
            }
        }

        if (!IsGameRunning)
        {
            return;
        }

        _analyzer.AddSample(snapshot);
        var report = _analyzer.Evaluate(TargetFps, _activeGoal);
        ApplyReportToUi(report);

        if (IsAutoWatchEnabled &&
            !_sessionTuned &&
            report.SuggestedGoal is { } suggestedGoal &&
            hw is not null &&
            eval is not null &&
            _activeGameItem is { ConfigExists: true })
        {
            var plan = _optimizationEngine.BuildPlan(_activeGameItem.Model, hw, eval, suggestedGoal);
            var changedCount = plan.Changes.Count(c => c.IsChanged);
            if (changedCount == 0)
            {
                _activeGoal = suggestedGoal;
                SessionGoalLabel = _strings.GetGoalLabel(_activeGoal);
                _sessionTuned = true;
                _stageKey = "ALIGNED";
                _stageGoal = suggestedGoal;
                _stageCount = 0;
                RecommendedActionText = _strings.GetLiveRecommendation(_stageKey, _stageGoal, 0);
                return;
            }

            _pendingPlan = plan;
            HasPendingAdjustment = true;
            _sessionTuned = true;

            if (AutoApplyImmediately)
            {
                ApplyPlanCore(plan, _activeGameItem, suggestedGoal);
            }
            else
            {
                _queuedExitPlan = plan with { Changes = plan.Changes.Where(c => c.IsChanged).ToList() };
                _queuedExitGame = _activeGameItem;
                _pendingBadgeKey = "QUEUED";
                PendingStatusBadge = _strings.GetLiveStatusBadge("QUEUED");
                _stageKey = "QUEUED";
                _stageGoal = suggestedGoal;
                _stageCount = changedCount;
                RecommendedActionText = _strings.GetLiveRecommendation(_stageKey, _stageGoal, _stageCount);
                AppendLog($"[queue] staged {suggestedGoal} ({changedCount} tweaks) for {_activeGameItem.Name} -> writes on exit");
            }
        }
    }

    [RelayCommand]
    private void SetTargetFps(string fpsValue)
    {
        if (int.TryParse(fpsValue, out var parsed) && parsed is >= 30 and <= 360)
        {
            TargetFps = parsed;
            AppendLog($"[cfg] target fps set to {parsed}");
        }
    }

    [RelayCommand]
    private void ApplyRecommendedNow()
    {
        var plan = _queuedExitPlan ?? _pendingPlan;
        var game = _queuedExitGame ?? _activeGameItem;
        if (plan is null || game is null || !game.ConfigExists)
        {
            return;
        }

        _queuedExitPlan = null;
        _queuedExitGame = null;
        ApplyPlanCore(plan, game, plan.Goal);
    }

    [RelayCommand]
    private void RunSystemAnalysisNow()
    {
        if (_lastSnapshot is null)
        {
            AppendLog("[scan] waiting for initial telemetry sample...");
            return;
        }

        var gpuLoad = _lastSnapshot.Gpu.LoadPercent;
        var tempText = _lastSnapshot.Gpu.TemperatureC.HasValue ? $"{_lastSnapshot.Gpu.TemperatureC.Value:0.#}°C" : "n/a";
        var vramPct = _lastSnapshot.Gpu.VramUsagePercent;
        var cpuLoad = _lastSnapshot.Cpu.LoadPercent;
        var ramPct = _lastSnapshot.Memory.UsagePercent;

        if (IsGameRunning)
        {
            var report = _analyzer.Evaluate(TargetFps, _activeGoal);
            ApplyReportToUi(report);
            AppendLog($"[scan] {ActiveGameName}: {report.Bottleneck} · GPU {gpuLoad:0}% ({tempText}) · VRAM {vramPct:0}% · CPU {cpuLoad:0}%");
        }
        else
        {
            var hwInfo = _lastHardware is not null && _lastEvaluation is not null
                ? $"{_lastEvaluation.ResolutionAdjustedTier} ({_lastHardware.Display.Width}x{_lastHardware.Display.Height}@{_lastHardware.Display.RefreshRateHz}Hz)"
                : "hardware ready";
            SessionSummary = $"System idle · {hwInfo} · GPU {gpuLoad:0}% ({tempText}) · VRAM {vramPct:0}% · RAM {ramPct:0}%";
            AppendLog($"[scan] {SessionSummary}");
        }
    }

    [RelayCommand]
    private void ClearEventLog() => EventLog.Clear();

    public void LoadDemoSessionForPreview(GameItemViewModel game, LiveSessionReport report, IReadOnlyList<string> sampleLogs)
    {
        _activeGameId = game.Id;
        _activeGameItem = game;
        _activeGoal = OptimizationGoal.Balanced;
        IsGameRunning = true;
        ActiveGameName = game.Name;
        ActiveProcessText = $"{NormalizeProcName(game.Model.Profile.ProcessNames?.FirstOrDefault() ?? game.BadgeCode)}.exe";
        _pendingBadgeKey = "QUEUED";
        _stageKey = "QUEUED";
        _stageGoal = OptimizationGoal.Competitive;
        _stageCount = 8;
        HasPendingAdjustment = true;

        ApplyReportToUi(report);
        RefreshLocalizedTexts();

        EventLog.Clear();
        foreach (var line in sampleLogs)
        {
            EventLog.Add(line);
        }
    }

    private void HandleGameLaunch(
        GameItemViewModel game,
        RunningGameMatch match,
        HardwareProfile? hw,
        HardwareEvaluation? eval)
    {
        _activeGameId = game.Id;
        _activeGameItem = game;
        _sessionTuned = false;
        _pendingPlan = null;
        _queuedExitPlan = null;
        _queuedExitGame = null;
        _lastReport = null;
        _analyzer.Reset();

        _activeGoal = hw is not null && eval is not null
            ? AutoConfigRecommender.Recommend(game.Model.Profile, hw, eval).Goal
            : OptimizationGoal.Balanced;

        IsGameRunning = true;
        ActiveGameName = game.Name;
        ActiveProcessText = $"{match.ProcessName}.exe";
        _pendingBadgeKey = "LIVE";
        _stageKey = "NONE";
        HasPendingAdjustment = false;
        BottleneckSeverity = 1;
        RefreshLocalizedTexts();

        AppendLog($"[watch] detected {match.ProcessName}.exe ({game.Name}) · base preset {_activeGoal}");

        if (AutoShowHudInGame)
        {
            _setHudVisible(true);
        }
    }

    private void HandleGameExit()
    {
        var exitedName = ActiveGameName;
        var stagedPlan = _queuedExitPlan;
        var stagedGame = _queuedExitGame;

        _activeGameId = null;
        _activeGameItem = null;
        _pendingPlan = null;
        _queuedExitPlan = null;
        _queuedExitGame = null;
        _lastReport = null;
        _sessionTuned = false;
        _analyzer.Reset();

        IsGameRunning = false;
        _pendingBadgeKey = "IDLE";
        _stageKey = "NONE";
        HasPendingAdjustment = false;
        BottleneckSeverity = 0;
        RefreshLocalizedTexts();

        AppendLog($"[watch] {exitedName} exited");

        if (AutoShowHudInGame)
        {
            _setHudVisible(false);
        }

        if (stagedPlan is not null && stagedGame is not null)
        {
            ApplyStagedPlanOnExitAsync(stagedPlan, stagedGame);
        }
    }

    private async void ApplyStagedPlanOnExitAsync(OptimizationPlan plan, GameItemViewModel game)
    {
        await Task.Delay(1200).ConfigureAwait(false);
        var result = _optimizationApplier.Apply(plan);

        void FinishUi()
        {
            if (result.Success)
            {
                game.BackupCount = _backupService.GetBackups(game.Id).Count;
                AppendLog($"[apply] wrote {plan.Changes.Count} tuned settings to {game.ConfigFileName} (backup saved)");
                SettingsApplied?.Invoke(game.Id, $"Live-tune updated {game.Name} ({plan.Changes.Count} tweaks)", true);
            }
            else
            {
                AppendLog($"[error] {result.Message}");
                SettingsApplied?.Invoke(game.Id, result.Message, false);
            }
        }

        if (Application.Current?.Dispatcher is { } dispatcher)
        {
            await dispatcher.InvokeAsync(FinishUi);
        }
        else
        {
            FinishUi();
        }
    }

    private void ApplyPlanCore(OptimizationPlan plan, GameItemViewModel game, OptimizationGoal nextGoal)
    {
        var filtered = plan with { Changes = plan.Changes.Where(c => c.IsChanged).ToList() };
        if (filtered.Changes.Count == 0)
        {
            return;
        }

        var result = _optimizationApplier.Apply(filtered);
        if (result.Success)
        {
            _activeGoal = nextGoal;
            SessionGoalLabel = _strings.GetGoalLabel(_activeGoal);
            game.BackupCount = _backupService.GetBackups(game.Id).Count;
            HasPendingAdjustment = false;
            _pendingBadgeKey = IsGameRunning ? "APPLIED" : "IDLE";
            PendingStatusBadge = _strings.GetLiveStatusBadge(_pendingBadgeKey);
            _stageKey = "APPLIED";
            _stageGoal = nextGoal;
            _stageCount = filtered.Changes.Count;
            RecommendedActionText = _strings.GetLiveRecommendation(_stageKey, _stageGoal, _stageCount);
            AppendLog($"[tune] applied {nextGoal} ({filtered.Changes.Count} tweaks) to {game.ConfigFileName}");
            SettingsApplied?.Invoke(game.Id, $"Applied {nextGoal} tuning to {game.Name}", true);
        }
        else
        {
            AppendLog($"[error] {result.Message}");
            SettingsApplied?.Invoke(game.Id, result.Message, false);
        }
    }

    private void ApplyReportToUi(LiveSessionReport report)
    {
        _lastReport = report;
        SessionAvgFpsDisplay = report.AverageFps > 0 ? $"{report.AverageFps:0}" : "—";
        SessionLowFpsDisplay = report.AverageOnePercentLow > 0 ? $"{report.AverageOnePercentLow:0}" : "—";
        SessionGpuAvgDisplay = $"{report.AverageGpuLoad:0}%";
        SessionVramPeakDisplay = $"{report.PeakVramPercent:0}%";
        SessionTempPeakDisplay = report.PeakGpuTempC > 0 ? $"{report.PeakGpuTempC:0}°C" : "—";
        SessionStuttersDisplay = report.TotalStutters.ToString();
        SessionSamplesDisplay = _strings.LiveSamplesLabel(report.SampleCount);
        BottleneckLabel = _strings.GetBottleneckLabel(report.Bottleneck);
        SessionSummary = report.SuggestedGoal is { } goal
            ? _strings.GetRecommendedGoalSummary(goal, report.Bottleneck)
            : _strings.GetRecommendedGoalSummary(_activeGoal, report.Bottleneck);

        BottleneckSeverity = report.Bottleneck switch
        {
            LiveBottleneck.Optimal => 1,
            LiveBottleneck.HeadroomAvailable => 1,
            LiveBottleneck.Analyzing => 1,
            LiveBottleneck.GpuBound => 2,
            LiveBottleneck.CpuBound => 2,
            LiveBottleneck.VramLimited => 3,
            LiveBottleneck.ThermalThrottling => 3,
            _ => 0
        };
    }

    private void RefreshLocalizedTexts()
    {
        SessionGoalLabel = _strings.GetGoalLabel(_activeGoal);
        PendingStatusBadge = _strings.GetLiveStatusBadge(_pendingBadgeKey);
        RecommendedActionText = _stageKey == "NONE" && IsGameRunning && _activeGameItem is not null
            ? (_strings.IsRussian
                ? $"Мониторинг {_activeGameItem.Name} (цель: {TargetFps} FPS)"
                : $"Monitoring {_activeGameItem.Name} against {TargetFps} fps target")
            : _strings.GetLiveRecommendation(_stageKey, _stageGoal, _stageCount);

        if (!IsGameRunning || _activeGameItem is null)
        {
            ActiveGameName = _strings.LiveIdleGame;
            ActiveProcessText = _strings.LiveProcessIdle;
            TopBarSessionBadge = _strings.GetLiveStatusBadge("IDLE");
            BottleneckLabel = _strings.GetBottleneckLabel(LiveBottleneck.Analyzing);
            if (!IsGameRunning)
            {
                BottleneckLabel = _strings.IsRussian ? "Ожидание" : "Idle";
                SessionSummary = _strings.LiveWaitingSummary;
                SessionSamplesDisplay = _strings.LiveSamplesLabel(0);
            }

            return;
        }

        TopBarSessionBadge = _strings.GetLiveStatusBadge("LIVE", _activeGameItem.BadgeCode);
        if (_lastReport is not null)
        {
            ApplyReportToUi(_lastReport);
        }
        else
        {
            BottleneckLabel = _strings.GetBottleneckLabel(LiveBottleneck.Analyzing);
            SessionSummary = _strings.GetRecommendedGoalSummary(_activeGoal, LiveBottleneck.Analyzing);
            SessionSamplesDisplay = _strings.LiveSamplesLabel(0);
        }
    }

    private void AppendLog(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        EventLog.Insert(0, line);
        while (EventLog.Count > MaxLogLines)
        {
            EventLog.RemoveAt(EventLog.Count - 1);
        }
    }

    private static string NormalizeProcName(string raw)
    {
        var trimmed = raw.Trim();
        return trimmed.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? trimmed[..^4]
            : trimmed;
    }
}
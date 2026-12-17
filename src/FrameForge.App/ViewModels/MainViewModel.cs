using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FrameForge.App.Services;
using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Telemetry;

namespace FrameForge.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly IHardwareDetector _hardwareDetector;
    private readonly IHardwareScorer _hardwareScorer;
    private readonly IGameProfileRepository _profileRepository;
    private readonly IGameDiscoveryService _discoveryService;
    private readonly IOptimizationEngine _optimizationEngine;
    private readonly IOptimizationApplier _optimizationApplier;
    private readonly IBackupService _backupService;
    private readonly IDialogService _dialogService;
    private readonly IShellService _shellService;

    private List<GameItemViewModel> _allGames = [];
    private List<SettingChangeViewModel> _allSettings = [];
    private CancellationTokenSource? _toastCts;
    private bool _suppressGoalRebuild;
    private bool _suppressCategoryFilter;

    [ObservableProperty]
    private bool _isGamesTabActive = true;

    [ObservableProperty]
    private bool _isLiveTuneTabActive;

    [ObservableProperty]
    private bool _isTelemetryTabActive;

    [ObservableProperty]
    private bool _isRigTabActive;

    [ObservableProperty]
    private bool _isDiffPreviewOpen;

    [ObservableProperty]
    private HardwareProfile? _hardwareProfile;

    [ObservableProperty]
    private HardwareEvaluation? _hardwareEvaluation;

    [ObservableProperty]
    private bool _showInstalledOnly = true;

    [ObservableProperty]
    private GameItemViewModel? _selectedGame;

    [ObservableProperty]
    private bool _isAutoMode = true;

    [ObservableProperty]
    private OptimizationGoal _selectedGoal = OptimizationGoal.Balanced;

    [ObservableProperty]
    private OptimizationPlan? _currentPlan;

    [ObservableProperty]
    private string _statusMessage = "Ready";

    [ObservableProperty]
    private bool _hasBackups;

    [ObservableProperty]
    private bool _canApply;

    [ObservableProperty]
    private string _gpuTitle = string.Empty;

    [ObservableProperty]
    private string _gpuSubtitle = string.Empty;

    [ObservableProperty]
    private string _gpuFeaturesLine = string.Empty;

    [ObservableProperty]
    private string _gpuTooltip = string.Empty;

    [ObservableProperty]
    private string _cpuTitle = string.Empty;

    [ObservableProperty]
    private string _cpuSubtitle = string.Empty;

    [ObservableProperty]
    private string _cpuTooltip = string.Empty;

    [ObservableProperty]
    private string _memoryTitle = string.Empty;

    [ObservableProperty]
    private string _memorySubtitle = string.Empty;

    [ObservableProperty]
    private string _displayTitle = string.Empty;

    [ObservableProperty]
    private string _displaySubtitle = string.Empty;

    [ObservableProperty]
    private int _gpuScore;

    [ObservableProperty]
    private int _cpuScore;

    [ObservableProperty]
    private string _resolutionScaleLabel = "1.00×";

    [ObservableProperty]
    private string _nativeTierLabel = string.Empty;

    [ObservableProperty]
    private string _sidebarHardwareSummary = string.Empty;

    [ObservableProperty]
    private string _systemProfileSummary = string.Empty;

    [ObservableProperty]
    private string _systemAutoBehaviorSummary = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = "All";

    [ObservableProperty]
    private bool _showChangedOnly;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private int _selectedChangesCount;

    [ObservableProperty]
    private int _totalChangedCount;

    [ObservableProperty]
    private int _optimalCount;

    [ObservableProperty]
    private string _heroMetadataLine = string.Empty;

    [ObservableProperty]
    private string _autoReasonText = string.Empty;

    [ObservableProperty]
    private string _applyButtonLabel = "Apply changes";

    [ObservableProperty]
    private string _toastMessage = string.Empty;

    [ObservableProperty]
    private bool _isToastVisible;

    [ObservableProperty]
    private bool _isToastSuccess = true;

    public AppStrings Loc => Telemetry.Loc;
    public TelemetryViewModel Telemetry { get; }
    public LiveTuneViewModel LiveTune { get; }
    public ObservableCollection<GameItemViewModel> Games { get; } = [];
    public ObservableCollection<CategoryTabItem> Categories { get; } = [];
    public ObservableCollection<SettingChangeViewModel> FilteredSettings { get; } = [];
    public ObservableCollection<ConfigDiffLine> DiffLines { get; } = [];

    public event Action? ActiveViewChanged;

    public bool IsGoalCompetitiveManual => !IsAutoMode && SelectedGoal == OptimizationGoal.Competitive;
    public bool IsGoalBalancedManual => !IsAutoMode && SelectedGoal == OptimizationGoal.Balanced;
    public bool IsGoalQualityManual => !IsAutoMode && SelectedGoal == OptimizationGoal.Quality;

    public MainViewModel(
        IHardwareDetector hardwareDetector,
        IHardwareScorer hardwareScorer,
        IGameProfileRepository profileRepository,
        IGameDiscoveryService discoveryService,
        IOptimizationEngine optimizationEngine,
        IOptimizationApplier optimizationApplier,
        IBackupService backupService,
        IDialogService dialogService,
        IShellService shellService,
        TelemetryViewModel telemetryViewModel,
        IProcessMonitor? processMonitor = null,
        bool deferInitialScan = false)
    {
        _hardwareDetector = hardwareDetector;
        _hardwareScorer = hardwareScorer;
        _profileRepository = profileRepository;
        _discoveryService = discoveryService;
        _optimizationEngine = optimizationEngine;
        _optimizationApplier = optimizationApplier;
        _backupService = backupService;
        _dialogService = dialogService;
        _shellService = shellService;
        Telemetry = telemetryViewModel;
        LiveTune = new LiveTuneViewModel(
            processMonitor,
            optimizationEngine,
            optimizationApplier,
            backupService,
            telemetryViewModel.SetHudVisible,
            telemetryViewModel.Loc);

        Telemetry.SnapshotApplied += snapshot =>
            LiveTune.ProcessTelemetryTick(snapshot, _allGames, HardwareProfile, HardwareEvaluation);

        LiveTune.SettingsApplied += (gameId, message, success) =>
        {
            StatusMessage = message;
            ShowToast(message, success);
            if (success && string.Equals(SelectedGame?.Id, gameId, StringComparison.OrdinalIgnoreCase))
            {
                RebuildPlan();
            }
        };

        Telemetry.Loc.LanguageChanged += (_, _) => OnLanguageChanged();

        if (!deferInitialScan)
        {
            ScanSystemCore(showToast: false);
        }
    }

    public async Task InitializeAsync(Action<double, string>? reportProgress = null)
    {
        reportProgress?.Invoke(0.22, Loc.IsRussian ? "Определение комплектующих..." : "Detecting hardware...");
        var (profile, evaluation) = await Task.Run(() =>
        {
            var hw = _hardwareDetector.Detect();
            var eval = _hardwareScorer.Evaluate(hw);
            return (hw, eval);
        });

        HardwareProfile = profile;
        HardwareEvaluation = evaluation;
        RefreshHardwareTexts();

        reportProgress?.Invoke(0.58, Loc.IsRussian ? "Поиск игр и конфигов..." : "Scanning games...");
        var discovered = await Task.Run(() =>
        {
            var profiles = _profileRepository.LoadAll();
            return _discoveryService.Discover(profiles);
        });

        _allGames = discovered
            .Select(g => new GameItemViewModel(g, _backupService.GetBackups(g.Profile.Id).Count, Loc))
            .ToList();
        ApplyGameFilter(null);

        reportProgress?.Invoke(0.86, Loc.IsRussian ? "Запуск телеметрии..." : "Starting telemetry...");
        await Telemetry.StartAsync();

        reportProgress?.Invoke(1.0, Loc.IsRussian ? "Готово" : "Ready");
    }

    partial void OnShowInstalledOnlyChanged(bool value) => ApplyGameFilter();

    partial void OnSelectedGameChanged(GameItemViewModel? value)
    {
        if (value is not null && !IsGamesTabActive)
        {
            ShowGamesTab();
        }

        RebuildPlan();
    }

    partial void OnIsAutoModeChanged(bool value) => NotifyGoalSelectionProperties();

    partial void OnSelectedGoalChanged(OptimizationGoal value)
    {
        NotifyGoalSelectionProperties();
        if (_suppressGoalRebuild)
        {
            return;
        }

        RebuildPlan();
    }

    partial void OnSelectedCategoryChanged(string value)
    {
        if (_suppressCategoryFilter)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            SelectedCategory = "All";
            return;
        }

        ApplySettingsFilter();
    }

    partial void OnShowChangedOnlyChanged(bool value) => ApplySettingsFilter();

    partial void OnSearchQueryChanged(string value) => ApplySettingsFilter();

    [RelayCommand]
    private void ShowGamesTab()
    {
        var changed = !IsGamesTabActive;
        IsGamesTabActive = true;
        IsLiveTuneTabActive = false;
        IsTelemetryTabActive = false;
        IsRigTabActive = false;
        if (changed)
        {
            ActiveViewChanged?.Invoke();
        }
    }

    [RelayCommand]
    private void ShowLiveTuneTab()
    {
        var changed = !IsLiveTuneTabActive;
        IsGamesTabActive = false;
        IsLiveTuneTabActive = true;
        IsTelemetryTabActive = false;
        IsRigTabActive = false;
        if (changed)
        {
            ActiveViewChanged?.Invoke();
        }
    }

    [RelayCommand]
    private void ShowTelemetryTab()
    {
        var changed = !IsTelemetryTabActive;
        IsGamesTabActive = false;
        IsLiveTuneTabActive = false;
        IsTelemetryTabActive = true;
        IsRigTabActive = false;
        if (changed)
        {
            ActiveViewChanged?.Invoke();
        }
    }

    [RelayCommand]
    private void ShowRigTab()
    {
        var changed = !IsRigTabActive;
        IsGamesTabActive = false;
        IsLiveTuneTabActive = false;
        IsTelemetryTabActive = false;
        IsRigTabActive = true;
        if (changed)
        {
            ActiveViewChanged?.Invoke();
        }
    }

    [RelayCommand]
    private void SetLanguage(string language) => Loc.SetLanguage(language);

    [RelayCommand]
    private void ScanSystem() => ScanSystemCore(showToast: true);

    [RelayCommand]
    private void SelectAutoGoal()
    {
        IsAutoMode = true;
        RebuildPlan();
    }

    [RelayCommand]
    private void SelectGoal(string goalName)
    {
        if (!Enum.TryParse<OptimizationGoal>(goalName, ignoreCase: true, out var goal))
        {
            return;
        }

        IsAutoMode = false;
        if (SelectedGoal == goal)
        {
            RebuildPlan();
        }
        else
        {
            SelectedGoal = goal;
        }
    }

    [RelayCommand]
    private void SelectCategory(string category)
    {
        if (!string.IsNullOrWhiteSpace(category))
        {
            SelectedCategory = category;
        }
    }

    [RelayCommand]
    private void SelectAllChanges()
    {
        foreach (var item in _allSettings.Where(s => s.IsChanged))
        {
            item.IsIncluded = true;
        }

        UpdateApplyState();
    }

    [RelayCommand]
    private void ClearAllChanges()
    {
        foreach (var item in _allSettings)
        {
            item.IsIncluded = false;
        }

        UpdateApplyState();
    }

    [RelayCommand]
    private void ToggleDiffPreview() => IsDiffPreviewOpen = !IsDiffPreviewOpen;

    [RelayCommand]
    private void ApplyPlan()
    {
        if (CurrentPlan is null || SelectedGame is null)
        {
            return;
        }

        var selectedChanges = _allSettings
            .Where(s => s.IsChanged && s.IsIncluded)
            .Select(s => s.Model)
            .ToList();

        if (selectedChanges.Count == 0)
        {
            return;
        }

        var filteredPlan = CurrentPlan with { Changes = selectedChanges };
        var result = _optimizationApplier.Apply(filteredPlan);
        StatusMessage = result.Message;
        ShowToast(result.Message, result.Success);

        if (result.Success)
        {
            SelectedGame.BackupCount = _backupService.GetBackups(SelectedGame.Id).Count;
            RebuildPlan();
        }
    }

    [RelayCommand]
    private void OptimizeAllInstalled()
    {
        if (HardwareProfile is null || HardwareEvaluation is null)
        {
            return;
        }

        var targets = _allGames.Where(g => g.ConfigExists).ToList();
        if (targets.Count == 0)
        {
            ShowToast(Loc.IsRussian ? "Конфиги игр на диске не найдены" : "No game configuration files found on disk", false);
            return;
        }

        var updatedGames = 0;
        var appliedTweaks = 0;

        foreach (var game in targets)
        {
            var recommendation = AutoConfigRecommender.Recommend(game.Model.Profile, HardwareProfile, HardwareEvaluation);
            var plan = _optimizationEngine.BuildPlan(game.Model, HardwareProfile, HardwareEvaluation, recommendation.Goal);
            var changed = plan.Changes.Where(c => c.IsChanged).ToList();
            if (changed.Count == 0)
            {
                continue;
            }

            var result = _optimizationApplier.Apply(plan with { Changes = changed });
            if (result.Success)
            {
                updatedGames++;
                appliedTweaks += changed.Count;
                game.BackupCount = _backupService.GetBackups(game.Id).Count;
            }
        }

        IsAutoMode = true;
        RebuildPlan();

        if (updatedGames == 0)
        {
            ShowToast(Loc.IsRussian ? "Все найденные игры уже настроены под ваш ПК" : "All detected games already match your hardware", true);
        }
        else
        {
            ShowToast(
                Loc.IsRussian
                    ? $"Автонастройка: {updatedGames} игр ({appliedTweaks} правок)"
                    : $"Auto-configured {updatedGames} games ({appliedTweaks} settings updated)",
                true);
        }
    }

    [RelayCommand]
    private void RestoreBackup()
    {
        if (SelectedGame is null || string.IsNullOrWhiteSpace(SelectedGame.Model.ConfigFilePath))
        {
            return;
        }

        var restored = _backupService.RestoreLatest(SelectedGame.Id, SelectedGame.Model.ConfigFilePath);
        var message = restored
            ? (Loc.IsRussian ? $"Восстановлен бэкап: {SelectedGame.Name}" : $"Restored backup for {SelectedGame.Name}")
            : (Loc.IsRussian ? $"Нет резервных копий: {SelectedGame.Name}" : $"No backups available for {SelectedGame.Name}");

        StatusMessage = message;
        ShowToast(message, restored);

        if (restored)
        {
            RebuildPlan();
        }
    }

    [RelayCommand]
    private void BrowseConfig()
    {
        if (SelectedGame is null)
        {
            return;
        }

        var picked = _dialogService.PickConfigFile(SelectedGame.Model.ConfigFilePath, SelectedGame.Format);
        if (string.IsNullOrWhiteSpace(picked))
        {
            return;
        }

        SelectedGame.UpdateConfigPath(picked, File.Exists(picked));
        RebuildPlan();
        StatusMessage = $"{Path.GetFileName(picked)}";
        ShowToast(Loc.IsRussian ? $"Открыт конфиг {SelectedGame.Name}" : $"Loaded config for {SelectedGame.Name}", true);
    }

    [RelayCommand]
    private void OpenConfigFolder()
    {
        if (SelectedGame?.Model.ConfigFilePath is { } path)
        {
            _shellService.OpenFolderForFile(path);
        }
    }

    private void ScanSystemCore(bool showToast)
    {
        var profile = _hardwareDetector.Detect();
        var evaluation = _hardwareScorer.Evaluate(profile);

        HardwareProfile = profile;
        HardwareEvaluation = evaluation;

        RefreshHardwareTexts();

        var profiles = _profileRepository.LoadAll();
        var discovered = _discoveryService.Discover(profiles);

        var previousId = SelectedGame?.Id;
        _allGames = discovered
            .Select(g => new GameItemViewModel(g, _backupService.GetBackups(g.Profile.Id).Count, Loc))
            .ToList();

        ApplyGameFilter(previousId);

        if (showToast)
        {
            ShowToast(Loc.IsRussian ? $"Определена {GpuTitle}" : $"Detected {GpuTitle}", true);
        }
    }

    private void ApplyGameFilter(string? preferredGameId = null)
    {
        var filtered = ShowInstalledOnly
            ? _allGames.Where(g => g.IsInstalled).ToList()
            : _allGames;

        if (filtered.Count == 0 && ShowInstalledOnly && _allGames.Count > 0)
        {
            filtered = _allGames;
        }

        Games.Clear();
        foreach (var item in filtered)
        {
            Games.Add(item);
        }

        var nextSelection = Games.FirstOrDefault(g => g.Id == preferredGameId) ?? Games.FirstOrDefault();
        SelectedGame = nextSelection;
    }

    private void RebuildPlan()
    {
        if (SelectedGame is null || HardwareProfile is null || HardwareEvaluation is null)
        {
            CurrentPlan = null;
            _allSettings = [];
            Categories.Clear();
            FilteredSettings.Clear();
            DiffLines.Clear();
            HasBackups = false;
            CanApply = false;
            HeroMetadataLine = string.Empty;
            AutoReasonText = string.Empty;
            return;
        }

        if (IsAutoMode)
        {
            var rec = AutoConfigRecommender.Recommend(SelectedGame.Model.Profile, HardwareProfile, HardwareEvaluation);
            _suppressGoalRebuild = true;
            SelectedGoal = rec.Goal;
            _suppressGoalRebuild = false;
            AutoReasonText = Loc.GetAutoReason(HardwareProfile, HardwareEvaluation.ResolutionAdjustedTier, SelectedGoal, isAutoGoal: true);
        }
        else
        {
            AutoReasonText = Loc.GetAutoReason(HardwareProfile, HardwareEvaluation.ResolutionAdjustedTier, SelectedGoal, isAutoGoal: false);
        }

        CurrentPlan = _optimizationEngine.BuildPlan(
            SelectedGame.Model,
            HardwareProfile,
            HardwareEvaluation,
            SelectedGoal);

        _allSettings = CurrentPlan.Changes
            .Select(c => new SettingChangeViewModel(c, UpdateApplyState))
            .ToList();

        RebuildCategories();
        ApplySettingsFilter();

        var backups = _backupService.GetBackups(SelectedGame.Id);
        SelectedGame.BackupCount = backups.Count;
        HasBackups = backups.Count > 0 && !string.IsNullOrWhiteSpace(SelectedGame.Model.ConfigFilePath);

        UpdateApplyState();
    }

    private void ApplySettingsFilter()
    {
        var query = SearchQuery.Trim();
        var filtered = _allSettings.Where(item =>
        {
            if (ShowChangedOnly && !item.IsChanged)
            {
                return false;
            }

            if (!string.Equals(SelectedCategory, "All", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(item.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (query.Length > 0 &&
                !item.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.Category.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.Key.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        });

        FilteredSettings.Clear();
        foreach (var item in filtered)
        {
            FilteredSettings.Add(item);
        }
    }

    private void UpdateApplyState()
    {
        TotalChangedCount = _allSettings.Count(s => s.IsChanged);
        OptimalCount = _allSettings.Count - TotalChangedCount;
        SelectedChangesCount = _allSettings.Count(s => s.IsChanged && s.IsIncluded);

        if (SelectedGame is not null && CurrentPlan is not null)
        {
            HeroMetadataLine = Loc.GetHeroMeta(
                SelectedGame.Engine,
                SelectedGame.ConfigFileName,
                SelectedGame.ConfigExists,
                TotalChangedCount,
                SelectedGame.BackupCount);
        }

        CanApply = SelectedGame is { ConfigExists: true } && SelectedChangesCount > 0;
        ApplyButtonLabel = Loc.GetApplyButtonLabel(SelectedChangesCount, TotalChangedCount);

        var includedChanges = _allSettings
            .Where(s => s.IsChanged && s.IsIncluded)
            .Select(s => s.Model)
            .ToList();

        DiffLines.Clear();
        foreach (var line in AutoConfigRecommender.BuildDiffLines(includedChanges))
        {
            DiffLines.Add(line);
        }

        if (DiffLines.Count == 0 && IsDiffPreviewOpen)
        {
            IsDiffPreviewOpen = false;
        }
    }

    private void NotifyGoalSelectionProperties()
    {
        OnPropertyChanged(nameof(IsGoalCompetitiveManual));
        OnPropertyChanged(nameof(IsGoalBalancedManual));
        OnPropertyChanged(nameof(IsGoalQualityManual));
    }

    private async void ShowToast(string message, bool isSuccess)
    {
        _toastCts?.Cancel();
        _toastCts?.Dispose();
        _toastCts = new CancellationTokenSource();
        var token = _toastCts.Token;

        ToastMessage = message;
        IsToastSuccess = isSuccess;
        IsToastVisible = true;

        try
        {
            await Task.Delay(3200, token);
            IsToastVisible = false;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static string FormatGpuName(string name) =>
        name
            .Replace("NVIDIA GeForce ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("AMD Radeon ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

    private static string FormatCpuName(string name)
    {
        var cleaned = name
            .Replace("(R)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("(TM)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("11th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("12th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("13th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("14th Gen ", string.Empty, StringComparison.OrdinalIgnoreCase);

        var atIndex = cleaned.IndexOf('@');
        if (atIndex > 0)
        {
            cleaned = cleaned[..atIndex];
        }

        return string.Join(' ', cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private void OnLanguageChanged()
    {
        RefreshHardwareTexts();
        foreach (var game in _allGames)
        {
            game.RefreshLocalization();
        }

        if (SelectedGame is not null && HardwareProfile is not null && HardwareEvaluation is not null)
        {
            AutoReasonText = Loc.GetAutoReason(HardwareProfile, HardwareEvaluation.ResolutionAdjustedTier, SelectedGoal, IsAutoMode);
            RebuildCategories();
        }

        UpdateApplyState();
    }

    private void RefreshHardwareTexts()
    {
        if (HardwareProfile is null || HardwareEvaluation is null)
        {
            return;
        }

        var profile = HardwareProfile;
        var evaluation = HardwareEvaluation;

        GpuTitle = FormatGpuName(profile.Gpu.Name);
        GpuSubtitle = $"{profile.Gpu.VramGb:0.#} GB VRAM";
        var features = new List<string> { "DirectX 12" };
        if (profile.Gpu.SupportsDlss)
        {
            features.Add("DLSS");
        }

        if (profile.Gpu.SupportsRayTracing)
        {
            features.Add("Ray Tracing");
        }

        GpuFeaturesLine = string.Join(" · ", features);
        GpuTooltip = $"{profile.Gpu.Name} ({profile.Gpu.VramGb:0.#} GB VRAM)";
        GpuScore = evaluation.GpuScore;

        CpuTitle = FormatCpuName(profile.Cpu.Name);
        CpuSubtitle = Loc.GetCpuSubtitle(profile.Cpu.PhysicalCores, profile.Cpu.LogicalProcessors);
        CpuTooltip = profile.Cpu.Name;
        CpuScore = evaluation.CpuScore;

        var roundedRamGb = Math.Round(profile.Memory.TotalGb);
        var ramLabel = Math.Abs(roundedRamGb - profile.Memory.TotalGb) <= 0.3
            ? $"{roundedRamGb:0} GB"
            : $"{profile.Memory.TotalGb:0.#} GB";
        MemoryTitle = ramLabel;
        MemorySubtitle = Loc.GetMemorySubtitle();

        DisplayTitle = $"{profile.Display.Width} × {profile.Display.Height}";
        DisplaySubtitle = Loc.GetDisplaySubtitle(profile.Display.RefreshRateHz);

        ResolutionScaleLabel = $"{evaluation.ResolutionScaleFactor:0.00}×";
        NativeTierLabel = Loc.GetTierLabel(evaluation.NativeTier);
        SidebarHardwareSummary = $"{GpuTitle} · {Loc.GetTierLabel(evaluation.ResolutionAdjustedTier)}";
        SystemProfileSummary = Loc.GetSystemProfileSummary(evaluation.ResolutionAdjustedTier, DisplayTitle, profile.Display.RefreshRateHz);
        SystemAutoBehaviorSummary = Loc.GetSystemAutoBehavior(evaluation.ResolutionAdjustedTier, GpuTitle, profile.Gpu.VramGb);
        StatusMessage = SidebarHardwareSummary;
    }

    private void RebuildCategories()
    {
        var distinctCategories = _allSettings
            .Select(s => s.Category)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var previousKey = SelectedCategory;
        _suppressCategoryFilter = true;
        Categories.Clear();
        Categories.Add(new CategoryTabItem("All", Loc.GetCategoryLabel("All")));
        foreach (var category in distinctCategories)
        {
            Categories.Add(new CategoryTabItem(category, Loc.GetCategoryLabel(category)));
        }

        var nextKey = Categories.Any(c => string.Equals(c.Key, previousKey, StringComparison.OrdinalIgnoreCase))
            ? previousKey
            : "All";
        SelectedCategory = nextKey;
        _suppressCategoryFilter = false;
    }
}

public sealed record CategoryTabItem(string Key, string Label);
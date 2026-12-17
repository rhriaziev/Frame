using CommunityToolkit.Mvvm.ComponentModel;
using FrameForge.Core.Games;
using FrameForge.Core.Hardware;
using FrameForge.Core.Optimization;
using FrameForge.Core.Telemetry;

namespace FrameForge.App.Services;

public sealed class AppStrings : ObservableObject
{
    public string Language { get; private set; } = "ru";

    public bool IsRussian => Language == "ru";
    public bool IsEnglish => Language == "en";

    public event EventHandler? LanguageChanged;

    public void SetLanguage(string language)
    {
        var normalized = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        if (string.Equals(Language, normalized, StringComparison.Ordinal))
        {
            return;
        }

        Language = normalized;
        OnPropertyChanged(string.Empty);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private string Pick(string ru, string en) => IsRussian ? ru : en;

    public string NavGames => Pick("Игры", "Games");
    public string NavLiveTune => Pick("Авто-тюнинг", "Live Tune");
    public string NavMonitor => Pick("Мониторинг", "Monitor");
    public string NavSystem => Pick("Система", "System");
    public string LangRuTooltip => "Русский интерфейс";
    public string LangEnTooltip => "English interface";

    public string TopHudShow => "HUD";
    public string TopHudHide => Pick("HUD вкл", "HUD on");
    public string TopHudTooltip => Pick("Показать или скрыть оверлей телеметрии поверх игры", "Show or hide the in-game telemetry overlay");
    public string MinimizeTooltip => Pick("Свернуть", "Minimize");
    public string MaximizeTooltip => Pick("Развернуть", "Maximize");
    public string CloseTooltip => Pick("Закрыть", "Close");

    public string GamesSidebarTitle => Pick("Библиотека", "Library");
    public string InstalledToggle => Pick("Установлены", "Installed");
    public string AutoConfigureAllBtn => Pick("Настроить все", "Auto-tune all");
    public string AutoConfigureAllTip => Pick("Автоматически подобрать и применить профиль под ваш ПК для всех установленных игр", "Automatically pick and apply the best preset for every installed game");

    public string BrowseConfigBtn => Pick("Выбрать файл", "Browse config");
    public string OpenFolderBtn => Pick("Папка", "Folder");
    public string GoalAuto => Pick("Авто", "Auto");
    public string GoalCompetitive => Pick("FPS", "FPS");
    public string GoalBalanced => Pick("Баланс", "Balanced");
    public string GoalQuality => Pick("Графика", "Quality");
    public string GoalAutoTip => Pick("Автоподбор режима по видеокарте, памяти и монитору", "Pick optimal preset automatically for your GPU, VRAM, and display");
    public string GoalCompTip => Pick("Максимум FPS и минимальная задержка", "Maximum FPS and lowest latency");
    public string GoalBalTip => Pick("Оптимальный баланс плавности и чёткости", "Best balance between sharpness and framerate");
    public string GoalQualTip => Pick("Приоритет визуального качества без переполнения VRAM", "Visual quality within safe VRAM limits");

    public string ChangesOnlyToggle => Pick("Изменения", "Changes");
    public string FilterSettingsPlaceholder => Pick("Поиск параметра...", "Filter settings...");
    public string SelectedAllBtn => Pick("Все", "All");
    public string SelectedNoneBtn => Pick("Сброс", "None");
    public string RawDiffBtn => Pick("Diff файла", "Raw diff");
    public string RestoreBackupBtn => Pick("Откатить", "Restore");
    public string AutoBackupLabel => Pick("Бэкап перед записью", "Auto-backup enabled");
    public string ApplyBtnIdle => Pick("Настройки оптимальны", "All optimal");
    public string ApplyBtnCount(int count) => IsRussian ? $"Применить ({count})" : $"Apply {count}";
    public string ApplySelectedTip => Pick("Записать отмеченные параметры в файл конфигурации игры", "Write selected changes to game configuration");
    public string SelectGameHint => Pick("Выберите игру слева", "Select a game");
    public string ConfigNotFoundBanner => Pick("Файл конфигурации не найден на диске. Нажмите «Выбрать файл» для ручного указания.", "Config file not found on disk. Click Browse config to locate it manually.");

    public string DiffModalTitle => Pick("Изменения конфигурации", "Configuration Diff");
    public string DiffCopyBtn => Pick("Копировать", "Copy");
    public string DiffCopiedBtn => Pick("Скопировано", "Copied");
    public string DiffDoneBtn => Pick("Готово", "Done");
    public string RestoreModalTitle => Pick("Восстановление из копии", "Restore Backup");
    public string RestoreModalSubtitle => Pick("Выберите резервную копию, чтобы вернуть прежний конфиг игры.", "Select a timestamped snapshot to revert your game config.");
    public string CancelBtn => Pick("Отмена", "Cancel");

    public string LiveTuneTitle => Pick("Авто-тюнинг", "Live Tune");
    public string LiveConfigFootnote => Pick("Работает только с файлами конфига, без вмешательства в процесс игры.", "Config-file tuning only; no process injection.");
    public string LiveAnalyzeNowBtn => Pick("Анализировать", "Analyze");
    public string LiveAutoWatchTitle => Pick("Следить за играми", "Watch running games");
    public string LiveAutoHudTitle => Pick("Открывать HUD в игре", "Auto-open HUD");
    public string LiveAutoHudDesc => Pick("Автоматически показывает компактный оверлей при обнаружении игры", "Shows the floating overlay automatically when a game launches");
    public string LiveSafeApplyTitle => Pick("Применять при выходе", "Apply safely on exit");
    public string LiveSafeApplyDesc => Pick("Копит изменения в сессии и записывает конфиг после закрытия игры", "Queues tuning changes while running and saves config once game exits");
    public string LiveInstantApplyTitle => Pick("Писать конфиг сразу", "Write config immediately");
    public string LiveInstantApplyDesc => Pick("Записывает изменения сразу, если движок не блокирует файл конфига", "Writes config file on detection for engines that hot-reload settings");
    public string LiveTargetFpsLabel => Pick("Целевой FPS", "Target FPS");
    public string LiveAvgFps => Pick("Средний FPS", "Avg FPS");
    public string LiveOnePercentLow => "1% Low";
    public string LiveGpuAvg => Pick("Загрузка GPU", "GPU Avg");
    public string LiveVramPeak => Pick("Пик VRAM", "VRAM Peak");
    public string LiveTempPeak => Pick("Пик темп.", "Temp Peak");
    public string LiveStutters => Pick("Фризы", "Stutters");
    public string LiveApplyNowBtn => Pick("Применить сейчас", "Apply now");
    public string LiveSessionLogTitle => Pick("Журнал сессии", "Session Log");
    public string LiveClearLogBtn => Pick("Очистить", "Clear");
    public string LiveIdleGame => Pick("Ожидание запуска игры", "Waiting for a game");
    public string LiveProcessIdle => Pick("ожидание процесса", "idle");
    public string LiveWaitingSummary => Pick("Запустите любую поддерживаемую игру для живого анализа телеметрии.", "Launch any supported game to start live telemetry evaluation.");
    public string LiveNoAdjustment => Pick("Корректировка не требуется", "No adjustment needed");
    public string LiveSamplesLabel(int count) => IsRussian ? $"Замеров: {count}/8" : $"Samples: {count}/8";

    public string MonitorTitle => Pick("Мониторинг", "Monitor");
    public string MonitorPauseBtn => Pick("Пауза", "Pause");
    public string MonitorResumeBtn => Pick("Продолжить", "Resume");
    public string MonitorSampleRateLabel => Pick("Частота", "Sample rate");
    public string MonitorIncludeDesktop => Pick("Рабочий стол (DWM)", "Desktop DWM");
    public string MonitorFpsLabel => "FPS";
    public string MonitorOnePercentLabel => "1% LOW";
    public string MonitorFrameTimeLabel => Pick("КАДР", "FRAME");
    public string MonitorGpuLabel => "GPU";
    public string MonitorCpuLabel => "CPU";
    public string MonitorRamLabel => Pick("ОЗУ", "RAM");
    public string MonitorLatencyLabel => Pick("ЗАДЕРЖКА", "LATENCY");
    public string MonitorCurveTitle => Pick("Кривая времени кадра (мс)", "Frametime Curve (ms)");
    public string MonitorMinLabel => Pick("Мин", "Min");
    public string MonitorAvgLabel => Pick("Средн", "Avg");
    public string MonitorP99Label => "P99";
    public string MonitorMaxLabel => Pick("Макс", "Max");
    public string MonitorStuttersLabel => Pick("Фризы", "Stutters");

    public string MonitorShowHudBtn => Pick("Показать", "Show");
    public string MonitorHideHudBtn => Pick("Скрыть", "Hide");
    public string MonitorAppearanceTitle => Pick("Оверлей HUD", "HUD Overlay");
    public string MonitorLayoutLabel => Pick("Режим вида", "Layout mode");
    public string LayoutInline => Pick("Строка", "Inline");
    public string LayoutList => Pick("Список", "List");
    public string LayoutMinimal => Pick("Компакт", "Minimal");
    public string MonitorScaleLabel => Pick("Размер оверлея", "HUD scale");
    public string MonitorOpacityLabel => Pick("Прозрачность фона", "Background opacity");
    public string MonitorPositionLabel => Pick("Позиция и закрепление", "Screen anchor & pin");
    public string MonitorClickThrough => Pick("Сквозные клики (не мешает в игре)", "Click-through mode");
    public string MonitorShowVram => Pick("Показывать VRAM", "Show VRAM");
    public string MonitorResetPos => Pick("Сбросить позицию", "Reset position");
    public string MonitorResetScale => "100%";
    public string MonitorPinned => Pick("Закреплён", "Pinned");
    public string MonitorPinHud => Pick("Закрепить", "Pin");
    public string MonitorMetricsTitle => Pick("Метрики на оверлее", "Visible Metrics");
    public string MonitorSystemSparklinesTitle => Pick("Графики нагрузки ПК", "System Load Curves");
    public string MonitorRestartAdminBtn => Pick("Запуск от админа", "Run as Admin");
    public string MonitorAnchorFree => Pick("Свободно", "Free");
    public string MonitorMaxSpikeLabel => Pick("Макс пик", "Max spike");
    public string MonitorHoverHint => Pick("Наведите на точку для детализации", "Hover curve to inspect");
    public string MonitorGpuLoadTitle => Pick("Нагрузка GPU", "GPU Load");
    public string MonitorGpuTempTitle => Pick("Температура GPU", "GPU Temp");
    public string MonitorCpuLoadTitle => Pick("Нагрузка CPU", "CPU Load");
    public string MonitorMemoryTitle => Pick("Память", "Memory");
    public string MonitorOverlayCfgSubtitle => Pick("Выберите угол экрана или перетащите оверлей", "Click screen zone or drag overlay");
    public string AnchorTopLeftTip => Pick("Верх-лево", "Top-Left");
    public string AnchorTopCenterTip => Pick("Верх-центр", "Top-Center");
    public string AnchorTopRightTip => Pick("Верх-право", "Top-Right");
    public string AnchorBottomLeftTip => Pick("Низ-лево", "Bottom-Left");
    public string AnchorBottomCenterTip => Pick("Низ-центр", "Bottom-Center");
    public string AnchorBottomRightTip => Pick("Низ-право", "Bottom-Right");
    public string LiveApplyStrategyLabel => Pick("Режим применения", "Apply strategy");
    public string LiveOnExitShort => Pick("При выходе", "On exit");
    public string LiveImmediateShort => Pick("Сразу", "Immediately");
    public string SystemScaleFactorPrefix => Pick("Коэффициент разрешения", "Resolution scale");
    public string LiveProcessBadgeLabel => Pick("Процесс", "Process");
    public string LivePresetBadgeLabel => Pick("Пресет", "Preset");

    public string ChipFps => "FPS";
    public string Chip1PctLow => "1% Low";
    public string ChipFrameTime => Pick("Время кадра", "Frame Time");
    public string ChipGraph => Pick("График", "Graph");
    public string ChipLatency => Pick("Задержка", "Latency");
    public string ChipGpu => "GPU";
    public string ChipCpu => "CPU";
    public string ChipRam => Pick("ОЗУ", "RAM");
    public string ChipVram => "VRAM";

    public string SystemTitle => Pick("Система", "System");
    public string RescanPcBtn => Pick("Обновить", "Rescan");
    public string SystemGpuLabel => Pick("Видеокарта", "GPU");
    public string SystemCpuLabel => Pick("Процессор", "CPU");
    public string SystemMemoryLabel => Pick("Память", "Memory");
    public string SystemDisplayLabel => Pick("Монитор", "Display");
    public string AutoProfileLead => Pick("Как Frame подбирает пресет под ваше железо:", "How Frame picks presets for your hardware:");

    public string HudHeaderStatus => Pick("Плавность", "Pacing");
    public string HudMenuPin => Pick("Закрепить HUD", "Pin HUD");
    public string HudMenuInline => Pick("Вид: Строка", "Layout: Inline");
    public string HudMenuList => Pick("Вид: Список", "Layout: List");
    public string HudMenuMinimal => Pick("Вид: Компакт", "Layout: Minimal");
    public string HudMenuZoomIn => Pick("Увеличить размер (+15%)", "Scale +15%");
    public string HudMenuZoomOut => Pick("Уменьшить размер (-15%)", "Scale -15%");
    public string HudMenuClickThrough => Pick("Сквозные клики", "Click-Through");
    public string HudMenuHide => Pick("Скрыть HUD", "Hide HUD");

    public string GetCategoryLabel(string key) => key switch
    {
        "All" => Pick("Все", "All"),
        "Display" => Pick("Экран", "Display"),
        "Effects" => Pick("Эффекты", "Effects"),
        "Lighting" => Pick("Освещение", "Lighting"),
        "Shadows" => Pick("Тени", "Shadows"),
        "Textures" => Pick("Текстуры", "Textures"),
        "Post-Processing" => Pick("Пост-эффекты", "Post-Processing"),
        "Upscaling" => Pick("Апскейлинг", "Upscaling"),
        _ => key
    };

    public string GetGoalLabel(OptimizationGoal goal) => goal switch
    {
        OptimizationGoal.Competitive => "FPS",
        OptimizationGoal.Balanced => Pick("Баланс", "Balanced"),
        OptimizationGoal.Quality => Pick("Графика", "Quality"),
        _ => goal.ToString()
    };

    public string GetTierLabel(HardwareTier tier) => tier switch
    {
        HardwareTier.Entry => Pick("Начальный", "Entry"),
        HardwareTier.MidRange => Pick("Средний", "Mid-Range"),
        HardwareTier.HighEnd => Pick("Высокий", "High-End"),
        HardwareTier.Enthusiast => Pick("Ультра", "Enthusiast"),
        _ => tier.ToString()
    };

    public string GetGameStatusLabel(bool isDetected, int pendingCount)
    {
        if (!isDetected)
        {
            return Pick("Нет", "Missing");
        }

        return pendingCount == 0
            ? Pick("Ок", "OK")
            : IsRussian ? $"{pendingCount} изм." : $"{pendingCount} diff";
    }

    public string GetHeroMeta(string engine, string configFile, bool isDetected, int pendingCount, int backupCount)
    {
        if (!isDetected)
        {
            return IsRussian
                ? $"{engine} · конфиг не найден"
                : $"{engine} · config not found";
        }

        if (IsRussian)
        {
            var status = pendingCount == 0
                ? "все настройки оптимальны"
                : $"{pendingCount} параметров отличаются от пресета";
            return backupCount > 0
                ? $"{engine} · {configFile} · {status} · копий: {backupCount}"
                : $"{engine} · {configFile} · {status}";
        }

        var enStatus = pendingCount == 0
            ? "all settings optimal"
            : $"{pendingCount} settings differ";
        return backupCount > 0
            ? $"{engine} · {configFile} · {enStatus} · {backupCount} backups"
            : $"{engine} · {configFile} · {enStatus}";
    }

    public string GetAutoReason(HardwareProfile hw, HardwareTier tier, OptimizationGoal goal, bool isAutoGoal)
    {
        var gpu = hw.Gpu.Name;
        var vram = $"{hw.Gpu.VramGb:0.#} GB";
        var res = $"{hw.Display.Width}x{hw.Display.Height}";
        var tierText = GetTierLabel(tier);
        var goalText = GetGoalLabel(goal);

        if (isAutoGoal)
        {
            return IsRussian
                ? $"Автовыбор «{goalText}» ({tierText}) для {gpu} ({vram}) при {res}"
                : $"Auto-selected {goalText} ({tierText}) for {gpu} ({vram}) at {res}";
        }

        return IsRussian
            ? $"Профиль «{goalText}» ({tierText}) при {res}"
            : $"{goalText} preset ({tierText}) at {res}";
    }

    public string GetTelemetryEtwStatus(bool isAdmin)
        => isAdmin
            ? Pick("ETW ядра активен", "ETW kernel active")
            : Pick("Демо-оценка (без админа)", "ETW requires Admin");

    public string GetGameReadyLabel(bool configExists, bool isInstalled) => (configExists, isInstalled) switch
    {
        (true, _) => Pick("Готова", "Ready"),
        (false, true) => Pick("Нет файла", "No config"),
        _ => Pick("Не устан.", "Missing")
    };

    public string GetCpuSubtitle(int cores, int threads)
        => IsRussian ? $"{cores} ядер · {threads} потоков" : $"{cores} cores · {threads} threads";

    public string GetMemorySubtitle() => Pick("Системная ОЗУ", "System memory");

    public string GetDisplaySubtitle(int hz)
        => IsRussian ? $"Монитор {hz} Гц" : $"{hz} Hz display";

    public string GetSystemProfileSummary(HardwareTier tier, string resTitle, int hz)
        => IsRussian
            ? $"Класс «{GetTierLabel(tier)}» · {resTitle} @ {hz} Гц"
            : $"{GetTierLabel(tier)} class at {resTitle} @ {hz} Hz";

    public string GetSystemAutoBehavior(HardwareTier tier, string gpuName, double vramGb) => tier switch
    {
        HardwareTier.Enthusiast or HardwareTier.HighEnd => IsRussian
            ? $"Режим «Авто» выбирает «Графика» для сюжетных игр и «FPS» для шутеров на {gpuName}."
            : $"Auto picks Quality for single-player titles and Competitive for high-refresh shooters on {gpuName}.",
        HardwareTier.MidRange => IsRussian
            ? $"Режим «Авто» выбирает «Баланс» для ААА-игр ({vramGb:0.#} ГБ VRAM) и «FPS» для сетевых шутеров."
            : $"Auto picks Balanced for AAA games ({vramGb:0.#} GB VRAM) and Competitive for fast multiplayer.",
        _ => IsRussian
            ? $"Режим «Авто» снижает нагрузку на VRAM и стабилизирует время кадра для {gpuName}."
            : $"Auto prioritizes higher framerate and lower VRAM pressure for smoother frame pacing on {gpuName}."
    };

    public string GetApplyButtonLabel(int selectedCount, int totalChanged) => selectedCount switch
    {
        0 when totalChanged == 0 => ApplyBtnIdle,
        0 => Pick("Выберите правки", "Select changes"),
        _ => ApplyBtnCount(selectedCount)
    };

    public string GetPacingStatus(FramePacingState state) => state switch
    {
        FramePacingState.Freeze => Pick("Фриз", "Freeze"),
        FramePacingState.Stutter => Pick("Рывки", "Stutter"),
        FramePacingState.Smooth => Pick("Плавно", "Smooth"),
        _ => Pick("Ожидание", "Idle")
    };

    public string GetTelemetryWaiting3d(bool isEtwActive)
        => isEtwActive
            ? Pick("Ожидание 3D-игры", "Waiting for 3D render")
            : Pick("Запустите от админа для ETW", "Launch as Admin for ETW FPS");

    public string GetFpsIdle(bool isEtwActive)
        => isEtwActive ? Pick("Пауза", "Idle") : "N/A";

    public string GetLiveStatusBadge(string key, string? code = null) => key switch
    {
        "LIVE" when !string.IsNullOrWhiteSpace(code) => IsRussian ? $"В ИГРЕ: {code}" : $"LIVE: {code}",
        "LIVE" => Pick("В ИГРЕ", "LIVE"),
        "QUEUED" => Pick("В ОЧЕРЕДИ", "QUEUED"),
        "APPLIED" => Pick("ГОТОВО", "APPLIED"),
        _ => Pick("ОЖИДАНИЕ", "IDLE")
    };

    public string GetLiveRecommendation(string stageKey, OptimizationGoal goal, int changedCount) => stageKey switch
    {
        "ALIGNED" => IsRussian
            ? $"Пресет «{GetGoalLabel(goal)}» уже оптимален (0 отличий)"
            : $"Preset aligned with {GetGoalLabel(goal)} (0 diffs)",
        "QUEUED" => IsRussian
            ? $"Подготовлен режим «{GetGoalLabel(goal)}» ({changedCount} изм.) · применится при выходе"
            : $"Staged {GetGoalLabel(goal)} preset ({changedCount} tweaks) · applies on exit",
        "APPLIED" => IsRussian
            ? $"Применён профиль «{GetGoalLabel(goal)}» ({changedCount} изм.); перезапустите игру при необходимости"
            : $"Applied {GetGoalLabel(goal)} ({changedCount} tweaks); restart game if needed",
        _ => LiveNoAdjustment
    };

    public string GetBottleneckLabel(LiveBottleneck b) => b switch
    {
        LiveBottleneck.Analyzing => Pick("Сбор данных", "Collecting"),
        LiveBottleneck.GpuBound => Pick("Упор в GPU", "GPU-Bound"),
        LiveBottleneck.CpuBound => Pick("Упор в CPU", "CPU-Bound"),
        LiveBottleneck.VramLimited => Pick("Нехватка VRAM", "VRAM-Limited"),
        LiveBottleneck.ThermalThrottling => Pick("Нагрев GPU", "Thermal"),
        LiveBottleneck.HeadroomAvailable => Pick("Есть запас", "Headroom"),
        LiveBottleneck.Optimal => Pick("Оптимально", "Optimal"),
        _ => Pick("Ожидание", "Idle")
    };

    public string GetRecommendedGoalSummary(OptimizationGoal goal, LiveBottleneck b) => b switch
    {
        LiveBottleneck.Analyzing => Pick("Накапливаем телеметрию для оценки стабильности FPS...", "Collecting rolling frame-time samples..."),
        LiveBottleneck.Optimal => Pick("Система держит целевой FPS без фризов и перегрева.", "System is holding target FPS smoothly."),
        LiveBottleneck.GpuBound => IsRussian
            ? $"Видеокарта нагружена полностью. Рекомендуем профиль «{GetGoalLabel(goal)}»."
            : $"GPU is saturated. Recommend switching to {GetGoalLabel(goal)}.",
        LiveBottleneck.VramLimited => IsRussian
            ? $"Видеопамять на пределе. Рекомендуем профиль «{GetGoalLabel(goal)}»."
            : $"VRAM pressure detected. Recommend switching to {GetGoalLabel(goal)}.",
        LiveBottleneck.ThermalThrottling => IsRussian
            ? $"Высокая температура GPU. Рекомендуем снизить нагрузку до «{GetGoalLabel(goal)}»."
            : $"Thermal headroom tight. Recommend {GetGoalLabel(goal)} preset.",
        LiveBottleneck.CpuBound => IsRussian
            ? $"Упор в процессор. Рекомендуем разгрузить CPU через «{GetGoalLabel(goal)}»."
            : $"CPU thread pressure detected. Recommend {GetGoalLabel(goal)} preset.",
        LiveBottleneck.HeadroomAvailable => IsRussian
            ? $"Есть свободный запас производительности. Можно повысить качество до «{GetGoalLabel(goal)}»."
            : $"Performance headroom available. Can upgrade to {GetGoalLabel(goal)}.",
        _ => string.Empty
    };
}

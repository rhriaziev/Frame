namespace FrameForge.Core.Telemetry;

public enum HudLayoutMode
{
    Inline = 0,
    List = 1,
    Minimal = 2
}

public enum HudAnchor
{
    Free = 0,
    TopLeft = 1,
    TopCenter = 2,
    TopRight = 3,
    BottomLeft = 4,
    BottomCenter = 5,
    BottomRight = 6
}

public sealed record HudSettings(
    HudLayoutMode Layout = HudLayoutMode.Inline,
    bool ShowFps = true,
    bool ShowOnePercentLow = true,
    bool ShowFrameTime = true,
    bool ShowLatency = true,
    bool ShowFrameTimeGraph = true,
    bool ShowGpu = true,
    bool ShowVram = false,
    bool ShowCpu = true,
    bool ShowRam = true,
    double BackgroundOpacity = 0.65,
    bool ClickThrough = false,
    double WindowLeft = 28.0,
    double WindowTop = 28.0,
    HudAnchor Anchor = HudAnchor.TopLeft,
    bool IsPinned = false,
    double Scale = 1.0,
    string Language = "ru");

public interface IHudSettingsStore
{
    HudSettings Load();
    void Save(HudSettings settings);
}

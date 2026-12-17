using FrameForge.Core.Telemetry;
using FrameForge.Infrastructure.Storage;
using Xunit;

namespace FrameForge.Tests;

public sealed class HudSettingsStoreTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"FrameForgeHudTests_{Guid.NewGuid():N}");

    [Fact]
    public void Load_ReturnsDefaultsWhenFileMissing()
    {
        var path = Path.Combine(_tempDir, "hud-settings.json");
        var store = new JsonHudSettingsStore(path);

        var loaded = store.Load();

        Assert.Equal(HudLayoutMode.Inline, loaded.Layout);
        Assert.Equal(HudAnchor.TopLeft, loaded.Anchor);
        Assert.False(loaded.IsPinned);
        Assert.Equal(1.0, loaded.Scale);
        Assert.Equal("ru", loaded.Language);
        Assert.True(loaded.ShowFps);
        Assert.True(loaded.ShowFrameTimeGraph);
        Assert.False(loaded.ClickThrough);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsCustomizedHudSettings()
    {
        var path = Path.Combine(_tempDir, "hud-settings.json");
        var store = new JsonHudSettingsStore(path);
        var custom = new HudSettings(
            Layout: HudLayoutMode.List,
            ShowFps: true,
            ShowOnePercentLow: false,
            ShowFrameTime: true,
            ShowLatency: false,
            ShowFrameTimeGraph: true,
            ShowGpu: true,
            ShowVram: true,
            ShowCpu: false,
            ShowRam: true,
            BackgroundOpacity: 0.76,
            ClickThrough: true,
            WindowLeft: 120.0,
            WindowTop: 64.0,
            Anchor: HudAnchor.BottomRight,
            IsPinned: true,
            Scale: 1.45,
            Language: "en");

        store.Save(custom);
        var loaded = store.Load();

        Assert.Equal(custom, loaded);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}

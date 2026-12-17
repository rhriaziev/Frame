using System.Text.Json;
using System.Text.Json.Serialization;
using FrameForge.Core.Telemetry;

namespace FrameForge.Infrastructure.Storage;

public sealed class JsonHudSettingsStore : IHudSettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _settingsPath;

    public JsonHudSettingsStore(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FrameForge",
            "hud-settings.json");
    }

    public HudSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new HudSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<HudSettings>(json, SerializerOptions) ?? new HudSettings();
        }
        catch
        {
            return new HudSettings();
        }
    }

    public void Save(HudSettings settings)
    {
        var directory = Path.GetDirectoryName(_settingsPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        var tempPath = Path.Combine(directory ?? Path.GetTempPath(), $".hud.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _settingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}

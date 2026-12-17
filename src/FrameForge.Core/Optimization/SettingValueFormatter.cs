namespace FrameForge.Core.Optimization;

public static class SettingValueFormatter
{
    public static string Format(string settingKey, string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return "—";
        }

        var value = rawValue.Trim();

        if (value.StartsWith("kSettingLevel_", StringComparison.OrdinalIgnoreCase))
        {
            return value["kSettingLevel_".Length..];
        }

        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
        {
            return "On";
        }

        if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        {
            return "Off";
        }

        if (IsAnisotropyKey(settingKey) && int.TryParse(value, out var afValue))
        {
            return afValue <= 1 ? "Off" : $"{afValue}x";
        }

        if (IsVsyncKey(settingKey))
        {
            return value switch
            {
                "0" => "Off",
                "1" => "On",
                _ => value
            };
        }

        if (IsRockstarUpscalerKey(settingKey))
        {
            return value switch
            {
                "0" => "Off",
                "1" => "Ultra Perf",
                "2" => "Quality",
                "3" => "Balanced",
                _ => value
            };
        }

        if (string.Equals(settingKey, "graphics.dlss", StringComparison.OrdinalIgnoreCase))
        {
            return value switch
            {
                "0" => "Off",
                "1" => "Quality",
                "2" => "Balanced",
                _ => value
            };
        }

        if (string.Equals(settingKey, "graphics.shadowmode", StringComparison.OrdinalIgnoreCase))
        {
            return value switch
            {
                "0" => "Off",
                "1" => "Hard",
                "2" => "Soft",
                _ => value
            };
        }

        if (string.Equals(settingKey, "water.quality", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(settingKey, "water.reflections", StringComparison.OrdinalIgnoreCase))
        {
            return value switch
            {
                "0" => "Low",
                "1" => "Medium",
                "2" => "High",
                _ => value
            };
        }

        if (string.Equals(settingKey, "puddles", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(settingKey, "water", StringComparison.OrdinalIgnoreCase))
        {
            return value switch
            {
                "0" => "All",
                "1" => "Medium",
                "2" => "Low",
                _ => value
            };
        }

        return value;
    }

    private static bool IsAnisotropyKey(string settingKey) =>
        settingKey.Contains("anisotropic", StringComparison.OrdinalIgnoreCase) ||
        settingKey.Contains("anisotropy", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(settingKey, "graphics.af", StringComparison.OrdinalIgnoreCase);

    private static bool IsVsyncKey(string settingKey) =>
        settingKey.Contains("vsync", StringComparison.OrdinalIgnoreCase);

    private static bool IsRockstarUpscalerKey(string settingKey) =>
        string.Equals(settingKey, "graphics/dlssIndex@value", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(settingKey, "graphics/fsr2Index@value", StringComparison.OrdinalIgnoreCase);
}

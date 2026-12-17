namespace FrameForge.Core.Optimization;

public sealed record SettingChange(
    string Key,
    string DisplayName,
    string Category,
    string? CurrentValue,
    string RecommendedValue)
{
    public bool IsChanged => !string.Equals(CurrentValue?.Trim(), RecommendedValue.Trim(), StringComparison.OrdinalIgnoreCase);
    public string CurrentDisplayValue => SettingValueFormatter.Format(Key, CurrentValue);
    public string RecommendedDisplayValue => SettingValueFormatter.Format(Key, RecommendedValue);
}

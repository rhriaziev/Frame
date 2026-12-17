using FrameForge.Core.Hardware;

namespace FrameForge.Core.Games;

public sealed record GameProfile(
    string Id,
    string Name,
    string Engine,
    string? SteamAppId,
    ConfigFormat ConfigFormat,
    ConfigLocation ConfigLocation,
    IReadOnlyList<SettingDescriptor> Settings,
    IReadOnlyList<VramCapRule>? VramCaps = null,
    IReadOnlyList<UpscalerRule>? UpscalerRules = null,
    IReadOnlyList<string>? ProcessNames = null);

public sealed record ConfigLocation(
    string PathTemplate,
    string? RelativeToInstallDir = null);

public sealed record SettingDescriptor(
    string Key,
    string DisplayName,
    string Category,
    Dictionary<HardwareTier, string> TierValues);

public sealed record VramCapRule(
    string SettingKey,
    double MaxVramGbExclusive,
    string CappedValue);

public sealed record UpscalerRule(
    string SettingKey,
    GpuVendor? RequiredVendor,
    bool RequiresDlss,
    OptimizationGoal? RequiredGoal,
    int? MinDisplayHeight,
    string Value);

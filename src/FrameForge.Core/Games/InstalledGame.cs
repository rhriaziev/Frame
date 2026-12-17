namespace FrameForge.Core.Games;

public sealed record InstalledGame(
    GameProfile Profile,
    string? InstallDirectory,
    string? ConfigFilePath,
    bool IsInstalled,
    bool ConfigExists,
    string? HeroImagePath = null,
    string? CoverImagePath = null,
    string? LogoImagePath = null);

using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using FrameForge.App.Services;
using FrameForge.Core.Games;

namespace FrameForge.App.ViewModels;

public sealed partial class GameItemViewModel : ObservableObject
{
    private readonly AppStrings? _strings;

    public GameItemViewModel(InstalledGame model, int backupCount, AppStrings? strings = null)
    {
        Model = model;
        _backupCount = backupCount;
        _strings = strings;
    }

    public InstalledGame Model { get; private set; }

    public string Id => Model.Profile.Id;
    public string Name => Model.Profile.Name;
    public string Engine => Model.Profile.Engine;
    public ConfigFormat Format => Model.Profile.ConfigFormat;
    public bool IsInstalled => Model.IsInstalled;
    public bool ConfigExists => Model.ConfigExists;
    public string ConfigPathDisplay => Model.ConfigFilePath ?? (_strings?.IsRussian == true ? "Конфиг не найден" : "Config not located");
    public string ConfigFileName => string.IsNullOrWhiteSpace(Model.ConfigFilePath)
        ? (_strings?.IsRussian == true ? "Нет файла" : "No config")
        : Path.GetFileName(Model.ConfigFilePath);

    public string? HeroImagePath => Model.HeroImagePath;
    public string? CoverImagePath => Model.CoverImagePath;
    public string? LogoImagePath => Model.LogoImagePath;
    public bool HasHeroImage => !string.IsNullOrWhiteSpace(HeroImagePath) && File.Exists(HeroImagePath);
    public bool HasCoverImage => !string.IsNullOrWhiteSpace(CoverImagePath) && File.Exists(CoverImagePath);

    public string BadgeCode => Id.ToLowerInvariant() switch
    {
        "rdr2" => "RDR2",
        "rust" => "RUST",
        "project-zomboid" => "PZ",
        "gta5" => "GTAV",
        "witcher3" => "W3",
        "cyberpunk2077" => "CP77",
        "cs2" => "CS2",
        _ => BuildFallbackBadge(Name)
    };

    [ObservableProperty]
    private int _backupCount;

    public string StatusLabel => _strings is not null
        ? _strings.GetGameReadyLabel(Model.ConfigExists, Model.IsInstalled)
        : Model switch
        {
            { ConfigExists: true } => "Ready",
            { IsInstalled: true } => "No config",
            _ => "Not installed"
        };

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(ConfigPathDisplay));
        OnPropertyChanged(nameof(ConfigFileName));
        OnPropertyChanged(nameof(StatusLabel));
    }

    public void UpdateConfigPath(string path, bool exists)
    {
        Model = Model with
        {
            ConfigFilePath = path,
            IsInstalled = Model.IsInstalled || exists,
            ConfigExists = exists
        };

        OnPropertyChanged(nameof(Model));
        OnPropertyChanged(nameof(IsInstalled));
        OnPropertyChanged(nameof(ConfigExists));
        OnPropertyChanged(nameof(ConfigPathDisplay));
        OnPropertyChanged(nameof(ConfigFileName));
        OnPropertyChanged(nameof(StatusLabel));
    }

    private static string BuildFallbackBadge(string name)
    {
        var initials = string.Concat(name
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(3)
            .Select(part => char.ToUpperInvariant(part[0])));

        return string.IsNullOrEmpty(initials) ? "GM" : initials;
    }
}

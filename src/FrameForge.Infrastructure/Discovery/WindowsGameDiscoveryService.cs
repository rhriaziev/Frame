using FrameForge.Core.Games;
using Microsoft.Win32;

namespace FrameForge.Infrastructure.Discovery;

public sealed class WindowsGameDiscoveryService : IGameDiscoveryService
{
    public IReadOnlyList<InstalledGame> Discover(IReadOnlyList<GameProfile> profiles)
    {
        var steamRoot = GetSteamInstallPath();
        var steamApps = ScanSteamLibraries(steamRoot);
        var discovered = new List<InstalledGame>(profiles.Count);

        foreach (var profile in profiles)
        {
            string? installDir = null;
            if (!string.IsNullOrWhiteSpace(profile.SteamAppId) &&
                steamApps.TryGetValue(profile.SteamAppId, out var foundDir))
            {
                installDir = foundDir;
            }

            var configPath = ResolveConfigPath(profile, installDir);
            var configExists = !string.IsNullOrWhiteSpace(configPath) && File.Exists(configPath);
            var isInstalled = !string.IsNullOrWhiteSpace(installDir) || configExists;
            var (heroPath, coverPath, logoPath) = ResolveSteamArtwork(steamRoot, profile.SteamAppId);

            discovered.Add(new InstalledGame(profile, installDir, configPath, isInstalled, configExists, heroPath, coverPath, logoPath));
        }

        return discovered
            .OrderByDescending(g => g.ConfigExists)
            .ThenByDescending(g => g.IsInstalled)
            .ThenBy(g => g.Profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public string? ResolveConfigPath(GameProfile profile, string? installDirectory)
    {
        if (!string.IsNullOrWhiteSpace(profile.ConfigLocation.RelativeToInstallDir))
        {
            if (string.IsNullOrWhiteSpace(installDirectory))
            {
                return null;
            }

            return Path.Combine(installDirectory, profile.ConfigLocation.RelativeToInstallDir);
        }

        var template = profile.ConfigLocation.PathTemplate;
        if (string.IsNullOrWhiteSpace(template))
        {
            return null;
        }

        if (template.Contains("$installDir", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(installDirectory))
            {
                return null;
            }

            template = template.Replace("$installDir", installDirectory, StringComparison.OrdinalIgnoreCase);
        }

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var expanded = template
            .Replace("%DOCUMENTS%", documents, StringComparison.OrdinalIgnoreCase)
            .Replace("%LOCALAPPDATA%", localAppData, StringComparison.OrdinalIgnoreCase)
            .Replace("%APPDATA%", appData, StringComparison.OrdinalIgnoreCase)
            .Replace("%USERPROFILE%", userProfile, StringComparison.OrdinalIgnoreCase);

        return Environment.ExpandEnvironmentVariables(expanded);
    }

    private static (string? HeroPath, string? CoverPath, string? LogoPath) ResolveSteamArtwork(string? steamRoot, string? steamAppId)
    {
        if (string.IsNullOrWhiteSpace(steamRoot) || string.IsNullOrWhiteSpace(steamAppId))
        {
            return (null, null, null);
        }

        var cacheDir = Path.Combine(steamRoot, "appcache", "librarycache", steamAppId);
        if (!Directory.Exists(cacheDir))
        {
            return (null, null, null);
        }

        try
        {
            var files = Directory.EnumerateFiles(cacheDir, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                            f.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var hero = files.FirstOrDefault(f =>
                Path.GetFileName(f).Contains("library_hero", StringComparison.OrdinalIgnoreCase) &&
                !Path.GetFileName(f).Contains("blur", StringComparison.OrdinalIgnoreCase));

            var cover = files.FirstOrDefault(f =>
                Path.GetFileName(f).Contains("header", StringComparison.OrdinalIgnoreCase))
                ?? files.FirstOrDefault(f =>
                    Path.GetFileName(f).Contains("library_600x900", StringComparison.OrdinalIgnoreCase));

            var logo = files.FirstOrDefault(f =>
                Path.GetFileName(f).StartsWith("logo", StringComparison.OrdinalIgnoreCase) &&
                f.EndsWith(".png", StringComparison.OrdinalIgnoreCase));

            return (hero, cover, logo);
        }
        catch
        {
            return (null, null, null);
        }
    }

    private static Dictionary<string, string> ScanSteamLibraries(string? steamRoot)
    {
        var apps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(steamRoot))
        {
            return apps;
        }

        var libraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { steamRoot };
        var vdfPath = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(vdfPath))
        {
            var vdfContent = File.ReadAllText(vdfPath);
            foreach (var libraryPath in SteamLibraryParser.ParseLibraryPaths(vdfContent))
            {
                libraries.Add(libraryPath);
            }
        }

        foreach (var library in libraries)
        {
            var steamAppsDir = Path.Combine(library, "steamapps");
            if (!Directory.Exists(steamAppsDir))
            {
                continue;
            }

            foreach (var acfFile in Directory.EnumerateFiles(steamAppsDir, "appmanifest_*.acf"))
            {
                var manifest = SteamLibraryParser.ParseAppManifest(File.ReadAllText(acfFile));
                if (manifest is null)
                {
                    continue;
                }

                var fullGameDir = Path.Combine(steamAppsDir, "common", manifest.InstallDir);
                if (Directory.Exists(fullGameDir))
                {
                    apps[manifest.AppId] = fullGameDir;
                }
            }
        }

        return apps;
    }

    private static string? GetSteamInstallPath()
    {
        using var hkcuKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        var hkcuPath = hkcuKey?.GetValue("SteamPath")?.ToString();
        if (!string.IsNullOrWhiteSpace(hkcuPath) && Directory.Exists(hkcuPath))
        {
            return hkcuPath.Replace('/', Path.DirectorySeparatorChar);
        }

        using var hklmKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
        var hklmPath = hklmKey?.GetValue("InstallPath")?.ToString();
        if (!string.IsNullOrWhiteSpace(hklmPath) && Directory.Exists(hklmPath))
        {
            return hklmPath;
        }

        return null;
    }
}

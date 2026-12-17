using System.Text.RegularExpressions;

namespace FrameForge.Infrastructure.Discovery;

public static partial class SteamLibraryParser
{
    public sealed record SteamAppManifest(string AppId, string Name, string InstallDir);

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex LibraryPathRegex();

    [GeneratedRegex("\"appid\"\\s+\"(\\d+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex AppIdRegex();

    [GeneratedRegex("\"name\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NameRegex();

    [GeneratedRegex("\"installdir\"\\s+\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex InstallDirRegex();

    public static IReadOnlyList<string> ParseLibraryPaths(string vdfContent)
    {
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in LibraryPathRegex().Matches(vdfContent))
        {
            var rawPath = match.Groups[1].Value.Replace("\\\\", "\\", StringComparison.Ordinal);
            if (!string.IsNullOrWhiteSpace(rawPath) && seen.Add(rawPath))
            {
                results.Add(rawPath);
            }
        }

        return results;
    }

    public static SteamAppManifest? ParseAppManifest(string acfContent)
    {
        var appIdMatch = AppIdRegex().Match(acfContent);
        var installDirMatch = InstallDirRegex().Match(acfContent);

        if (!appIdMatch.Success || !installDirMatch.Success)
        {
            return null;
        }

        var nameMatch = NameRegex().Match(acfContent);
        var name = nameMatch.Success ? nameMatch.Groups[1].Value : installDirMatch.Groups[1].Value;

        return new SteamAppManifest(
            appIdMatch.Groups[1].Value,
            name,
            installDirMatch.Groups[1].Value);
    }
}

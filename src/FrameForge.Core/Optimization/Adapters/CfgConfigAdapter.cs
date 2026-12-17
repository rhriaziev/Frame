using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization.Adapters;

public sealed class CfgConfigAdapter : IConfigAdapter
{
    public ConfigFormat Format => ConfigFormat.Cfg;

    public IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys)
    {
        var lookup = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in SplitLines(content))
        {
            if (!TryParseLine(rawLine, out var key, out var value, out _))
            {
                continue;
            }

            if (lookup.Contains(key))
            {
                result[key] = value;
            }
        }

        return result;
    }

    public string ApplyValues(string content, IReadOnlyDictionary<string, string> updates)
    {
        if (updates.Count == 0)
        {
            return content;
        }

        var lineEnding = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = SplitLines(content).ToList();
        var remaining = new Dictionary<string, string>(updates, StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Count; i++)
        {
            if (!TryParseLine(lines[i], out var key, out _, out var wasQuoted))
            {
                continue;
            }

            if (remaining.TryGetValue(key, out var newValue))
            {
                lines[i] = wasQuoted ? $"{key} \"{newValue}\"" : $"{key} {newValue}";
                remaining.Remove(key);
            }
        }

        foreach (var (key, value) in remaining)
        {
            lines.Add($"{key} \"{value}\"");
        }

        return string.Join(lineEnding, lines);
    }

    private static bool TryParseLine(string rawLine, out string key, out string value, out bool wasQuoted)
    {
        key = string.Empty;
        value = string.Empty;
        wasQuoted = false;

        var trimmed = rawLine.Trim();
        if (trimmed.Length == 0 || trimmed.StartsWith("//", StringComparison.Ordinal) || trimmed.StartsWith('#'))
        {
            return false;
        }

        var separatorIndex = trimmed.IndexOfAny([' ', '\t']);
        if (separatorIndex <= 0)
        {
            return false;
        }

        key = trimmed[..separatorIndex].Trim();
        var rawValue = trimmed[(separatorIndex + 1)..].Trim();

        if (rawValue.Length >= 2 && rawValue.StartsWith('"') && rawValue.EndsWith('"'))
        {
            wasQuoted = true;
            value = rawValue[1..^1];
        }
        else
        {
            value = rawValue;
        }

        return true;
    }

    private static string[] SplitLines(string content) =>
        content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
}

using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization.Adapters;

public sealed class IniConfigAdapter : IConfigAdapter
{
    public ConfigFormat Format => ConfigFormat.Ini;

    public IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys)
    {
        var keyList = keys.ToList();
        var lookup = new HashSet<string>(keyList, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var currentSection = string.Empty;

        foreach (var rawLine in SplitLines(content))
        {
            var trimmed = rawLine.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(';') || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (trimmed.StartsWith('[') && trimmed.EndsWith(']') && trimmed.Length >= 2)
            {
                currentSection = trimmed[1..^1].Trim();
                continue;
            }

            var eqIndex = trimmed.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            var keyName = trimmed[..eqIndex].Trim();
            var value = trimmed[(eqIndex + 1)..].Trim();
            var fullKey = string.IsNullOrEmpty(currentSection) ? keyName : $"{currentSection}/{keyName}";

            if (lookup.Contains(fullKey))
            {
                result[fullKey] = value;
            }
            else if (string.IsNullOrEmpty(currentSection) && lookup.Contains(keyName))
            {
                result[keyName] = value;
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
        var sectionRanges = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var currentSection = string.Empty;

        for (var i = 0; i < lines.Count; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(';') || trimmed.StartsWith('#'))
            {
                continue;
            }

            if (trimmed.StartsWith('[') && trimmed.EndsWith(']') && trimmed.Length >= 2)
            {
                if (!string.IsNullOrEmpty(currentSection))
                {
                    sectionRanges[currentSection] = i;
                }

                currentSection = trimmed[1..^1].Trim();
                sectionRanges[currentSection] = i + 1;
                continue;
            }

            var eqIndex = trimmed.IndexOf('=');
            if (eqIndex <= 0)
            {
                continue;
            }

            var keyName = trimmed[..eqIndex].Trim();
            var fullKey = string.IsNullOrEmpty(currentSection) ? keyName : $"{currentSection}/{keyName}";

            if (remaining.TryGetValue(fullKey, out var newValue))
            {
                lines[i] = FormatUpdatedLine(lines[i], keyName, newValue);
                remaining.Remove(fullKey);
            }
            else if (string.IsNullOrEmpty(currentSection) && remaining.TryGetValue(keyName, out var flatValue))
            {
                lines[i] = FormatUpdatedLine(lines[i], keyName, flatValue);
                remaining.Remove(keyName);
            }

            if (!string.IsNullOrEmpty(currentSection))
            {
                sectionRanges[currentSection] = i + 1;
            }
        }

        if (!string.IsNullOrEmpty(currentSection) && !sectionRanges.ContainsKey(currentSection))
        {
            sectionRanges[currentSection] = lines.Count;
        }

        var groupedAppends = remaining
            .Select(kvp => (Parsed: SplitSectionAndKey(kvp.Key), kvp.Value))
            .GroupBy(x => x.Parsed.Section, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var offset = 0;
        foreach (var group in groupedAppends)
        {
            var section = group.Key;
            if (string.IsNullOrEmpty(section))
            {
                foreach (var item in group)
                {
                    lines.Add($"{item.Parsed.Key}={item.Value}");
                }

                continue;
            }

            if (sectionRanges.TryGetValue(section, out var insertAt))
            {
                var adjustedIndex = Math.Clamp(insertAt + offset, 0, lines.Count);
                var toInsert = group.Select(item => $"{item.Parsed.Key}={item.Value}").ToList();
                lines.InsertRange(adjustedIndex, toInsert);
                offset += toInsert.Count;
            }
            else
            {
                if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[^1]))
                {
                    lines.Add(string.Empty);
                }

                lines.Add($"[{section}]");
                foreach (var item in group)
                {
                    lines.Add($"{item.Parsed.Key}={item.Value}");
                }
            }
        }

        return string.Join(lineEnding, lines);
    }

    private static string FormatUpdatedLine(string originalLine, string keyName, string newValue)
    {
        var eqIndex = originalLine.IndexOf('=');
        if (eqIndex <= 0)
        {
            return $"{keyName}={newValue}";
        }

        var prefix = originalLine[..(eqIndex + 1)];
        var afterEq = originalLine[(eqIndex + 1)..];
        var leadingSpaces = afterEq.TakeWhile(char.IsWhiteSpace).Count();
        return prefix + afterEq[..leadingSpaces] + newValue;
    }

    private static (string Section, string Key) SplitSectionAndKey(string key)
    {
        var slashIndex = key.IndexOf('/');
        return slashIndex > 0
            ? (key[..slashIndex].Trim(), key[(slashIndex + 1)..].Trim())
            : (string.Empty, key.Trim());
    }

    private static string[] SplitLines(string content) =>
        content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
}

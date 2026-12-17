using System.Text.RegularExpressions;
using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization.Adapters;

public sealed partial class ValveKeyValuesAdapter : IConfigAdapter
{
    public ConfigFormat Format => ConfigFormat.ValveKeyValues;

    [GeneratedRegex("^(\\s*)\"([^\"]+)\"(\\s+)\"([^\"]*)\"(.*)$", RegexOptions.Compiled)]
    private static partial Regex KeyValueLineRegex();

    public IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys)
    {
        var lookup = new HashSet<string>(keys, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in SplitLines(content))
        {
            var match = KeyValueLineRegex().Match(rawLine);
            if (!match.Success)
            {
                continue;
            }

            var key = match.Groups[2].Value;
            var value = match.Groups[4].Value;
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

        if (string.IsNullOrWhiteSpace(content))
        {
            var createdLines = new List<string> { "\"VideoConfig\"", "{" };
            createdLines.AddRange(updates.Select(kvp => $"\t\"{kvp.Key}\"\t\t\"{kvp.Value}\""));
            createdLines.Add("}");
            return string.Join("\r\n", createdLines);
        }

        var lineEnding = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = SplitLines(content).ToList();
        var remaining = new Dictionary<string, string>(updates, StringComparer.OrdinalIgnoreCase);
        var lastClosingBraceIndex = -1;

        for (var i = 0; i < lines.Count; i++)
        {
            if (lines[i].Trim() == "}")
            {
                lastClosingBraceIndex = i;
            }

            var match = KeyValueLineRegex().Match(lines[i]);
            if (!match.Success)
            {
                continue;
            }

            var key = match.Groups[2].Value;
            if (remaining.TryGetValue(key, out var newValue))
            {
                var indent = match.Groups[1].Value;
                var spacing = match.Groups[3].Value;
                var suffix = match.Groups[5].Value;
                lines[i] = $"{indent}\"{key}\"{spacing}\"{newValue}\"{suffix}";
                remaining.Remove(key);
            }
        }

        if (remaining.Count > 0)
        {
            var insertIndex = lastClosingBraceIndex >= 0 ? lastClosingBraceIndex : lines.Count;
            var newLines = remaining.Select(kvp => $"\t\"{kvp.Key}\"\t\t\"{kvp.Value}\"").ToList();
            lines.InsertRange(insertIndex, newLines);
        }

        return string.Join(lineEnding, lines);
    }

    private static string[] SplitLines(string content) =>
        content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
}

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization.Adapters;

public sealed class JsonConfigAdapter : IConfigAdapter
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    public ConfigFormat Format => ConfigFormat.Json;

    public IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(content))
        {
            return result;
        }

        var root = JsonNode.Parse(content);
        if (root is null)
        {
            return result;
        }

        foreach (var key in keys)
        {
            var node = ResolveNode(root, key, createMissing: false);
            if (node is not null)
            {
                result[key] = node.ToString();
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

        var root = string.IsNullOrWhiteSpace(content)
            ? new JsonObject()
            : JsonNode.Parse(content) ?? new JsonObject();

        foreach (var (key, value) in updates)
        {
            SetNodeValue(root, key, value);
        }

        return root.ToJsonString(WriteOptions);
    }

    private static JsonNode? ResolveNode(JsonNode root, string path, bool createMissing)
    {
        var segments = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var current = root;

        foreach (var segment in segments)
        {
            current = StepInto(current, segment, createMissing, createAsArray: false);
            if (current is null)
            {
                return null;
            }
        }

        return current;
    }

    private static void SetNodeValue(JsonNode root, string path, string rawValue)
    {
        var segments = path.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0)
        {
            return;
        }

        var current = root;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            var nextIsFilter = segments[i + 1].Contains('[');
            current = StepInto(current, segments[i], createMissing: true, createAsArray: nextIsFilter);
            if (current is null)
            {
                return;
            }
        }

        var leaf = segments[^1];
        if (current is JsonObject obj)
        {
            obj.TryGetPropertyValue(FindPropertyName(obj, leaf), out var existing);
            var targetName = FindPropertyName(obj, leaf);
            obj[targetName] = CreateTypedValue(rawValue, existing);
        }
    }

    private static JsonNode? StepInto(JsonNode current, string segment, bool createMissing, bool createAsArray)
    {
        var bracketStart = segment.IndexOf('[');
        if (bracketStart < 0)
        {
            if (current is not JsonObject obj)
            {
                return null;
            }

            var propName = FindPropertyName(obj, segment);
            if (obj.TryGetPropertyValue(propName, out var child) && child is not null)
            {
                return child;
            }

            if (!createMissing)
            {
                return null;
            }

            JsonNode created = createAsArray ? new JsonArray() : new JsonObject();
            obj[propName] = created;
            return created;
        }

        var bracketEnd = segment.IndexOf(']', bracketStart);
        if (bracketEnd <= bracketStart)
        {
            return null;
        }

        var arrayProp = segment[..bracketStart].Trim();
        var filterExpr = segment[(bracketStart + 1)..bracketEnd];
        var eqIndex = filterExpr.IndexOf('=');
        if (eqIndex <= 0)
        {
            return null;
        }

        var filterKey = filterExpr[..eqIndex].Trim();
        var filterValue = filterExpr[(eqIndex + 1)..].Trim();

        if (current is not JsonObject parentObj)
        {
            return null;
        }

        var resolvedArrayProp = FindPropertyName(parentObj, arrayProp);
        if (!parentObj.TryGetPropertyValue(resolvedArrayProp, out var arrayNode) || arrayNode is not JsonArray array)
        {
            if (!createMissing)
            {
                return null;
            }

            array = [];
            parentObj[resolvedArrayProp] = array;
        }

        foreach (var item in array)
        {
            if (item is JsonObject itemObj)
            {
                var keyName = FindPropertyName(itemObj, filterKey);
                if (itemObj.TryGetPropertyValue(keyName, out var valNode) &&
                    string.Equals(valNode?.ToString(), filterValue, StringComparison.OrdinalIgnoreCase))
                {
                    return itemObj;
                }
            }
        }

        if (!createMissing)
        {
            return null;
        }

        var createdItem = new JsonObject
        {
            [filterKey] = JsonValue.Create(filterValue)
        };
        array.Add(createdItem);
        return createdItem;
    }

    private static string FindPropertyName(JsonObject obj, string requested)
    {
        foreach (var pair in obj)
        {
            if (string.Equals(pair.Key, requested, StringComparison.OrdinalIgnoreCase))
            {
                return pair.Key;
            }
        }

        return requested;
    }

    private static JsonNode CreateTypedValue(string rawValue, JsonNode? existing)
    {
        if (existing is JsonValue existingVal)
        {
            var kind = existingVal.GetValueKind();
            if (kind == JsonValueKind.True || kind == JsonValueKind.False)
            {
                if (bool.TryParse(rawValue, out var boolVal))
                {
                    return JsonValue.Create(boolVal)!;
                }
            }
            else if (kind == JsonValueKind.Number)
            {
                if (long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var longVal))
                {
                    return JsonValue.Create(longVal)!;
                }

                if (double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var doubleVal))
                {
                    return JsonValue.Create(doubleVal)!;
                }
            }
            else if (kind == JsonValueKind.String)
            {
                return JsonValue.Create(rawValue)!;
            }
        }

        if (bool.TryParse(rawValue, out var parsedBool))
        {
            return JsonValue.Create(parsedBool)!;
        }

        if (long.TryParse(rawValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedLong))
        {
            return JsonValue.Create(parsedLong)!;
        }

        if (double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedDouble))
        {
            return JsonValue.Create(parsedDouble)!;
        }

        return JsonValue.Create(rawValue)!;
    }
}

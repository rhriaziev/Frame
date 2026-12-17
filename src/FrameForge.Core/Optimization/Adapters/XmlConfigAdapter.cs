using System.Xml.Linq;
using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization.Adapters;

public sealed class XmlConfigAdapter : IConfigAdapter
{
    public ConfigFormat Format => ConfigFormat.Xml;

    public IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(content))
        {
            return result;
        }

        var doc = XDocument.Parse(content, LoadOptions.PreserveWhitespace);
        var root = doc.Root;
        if (root is null)
        {
            return result;
        }

        foreach (var key in keys)
        {
            var (segments, attributeName) = ParseKey(key);
            var element = Navigate(root, segments, createMissing: false);
            if (element is null)
            {
                continue;
            }

            if (attributeName is not null)
            {
                var attr = element.Attribute(attributeName);
                if (attr is not null)
                {
                    result[key] = attr.Value;
                }
            }
            else
            {
                result[key] = element.Value.Trim();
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

        var doc = string.IsNullOrWhiteSpace(content)
            ? new XDocument(new XElement("Settings"))
            : XDocument.Parse(content, LoadOptions.PreserveWhitespace);

        var root = doc.Root ?? throw new InvalidOperationException("XML configuration does not contain a root element.");

        foreach (var (key, value) in updates)
        {
            var (segments, attributeName) = ParseKey(key);
            var element = Navigate(root, segments, createMissing: true)!;

            if (attributeName is not null)
            {
                element.SetAttributeValue(attributeName, value);
            }
            else
            {
                element.Value = value;
            }
        }

        using var writer = new StringWriter();
        doc.Save(writer, SaveOptions.DisableFormatting);
        return writer.ToString();
    }

    private static (string[] Segments, string? AttributeName) ParseKey(string key)
    {
        var atIndex = key.IndexOf('@');
        string? attributeName = null;
        var elementPath = key;

        if (atIndex >= 0)
        {
            attributeName = key[(atIndex + 1)..].Trim();
            elementPath = key[..atIndex];
        }

        var segments = elementPath.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return (segments, attributeName);
    }

    private static XElement? Navigate(XElement root, string[] segments, bool createMissing)
    {
        var current = root;
        foreach (var segment in segments)
        {
            var child = current.Elements()
                .FirstOrDefault(e => string.Equals(e.Name.LocalName, segment, StringComparison.OrdinalIgnoreCase));

            if (child is null)
            {
                if (!createMissing)
                {
                    return null;
                }

                child = new XElement(segment);
                current.Add(child);
            }

            current = child;
        }

        return current;
    }
}

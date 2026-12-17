using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization;

public interface IConfigAdapter
{
    ConfigFormat Format { get; }
    IReadOnlyDictionary<string, string> ReadValues(string content, IEnumerable<string> keys);
    string ApplyValues(string content, IReadOnlyDictionary<string, string> updates);
}

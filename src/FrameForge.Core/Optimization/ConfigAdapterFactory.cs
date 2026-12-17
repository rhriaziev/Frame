using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization;

public sealed class ConfigAdapterFactory(IEnumerable<IConfigAdapter> adapters) : IConfigAdapterFactory
{
    private readonly Dictionary<ConfigFormat, IConfigAdapter> _adapters = adapters.ToDictionary(a => a.Format);

    public IConfigAdapter GetAdapter(ConfigFormat format) =>
        _adapters.TryGetValue(format, out var adapter)
            ? adapter
            : throw new NotSupportedException($"No config adapter registered for format '{format}'.");
}

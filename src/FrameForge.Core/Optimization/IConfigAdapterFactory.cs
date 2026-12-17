using FrameForge.Core.Games;

namespace FrameForge.Core.Optimization;

public interface IConfigAdapterFactory
{
    IConfigAdapter GetAdapter(ConfigFormat format);
}

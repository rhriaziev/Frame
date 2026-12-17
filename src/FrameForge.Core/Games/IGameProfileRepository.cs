namespace FrameForge.Core.Games;

public interface IGameProfileRepository
{
    IReadOnlyList<GameProfile> LoadAll();
}

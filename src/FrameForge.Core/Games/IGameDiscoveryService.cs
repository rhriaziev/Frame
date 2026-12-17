namespace FrameForge.Core.Games;

public interface IGameDiscoveryService
{
    IReadOnlyList<InstalledGame> Discover(IReadOnlyList<GameProfile> profiles);
    string? ResolveConfigPath(GameProfile profile, string? installDirectory);
}

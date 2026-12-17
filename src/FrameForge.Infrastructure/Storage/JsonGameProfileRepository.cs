using System.Text.Json;
using System.Text.Json.Serialization;
using FrameForge.Core.Games;

namespace FrameForge.Infrastructure.Storage;

public sealed class JsonGameProfileRepository : IGameProfileRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _profilesDirectory;

    public JsonGameProfileRepository(string? profilesDirectory = null)
    {
        _profilesDirectory = profilesDirectory ?? Path.Combine(AppContext.BaseDirectory, "Profiles");
    }

    public IReadOnlyList<GameProfile> LoadAll()
    {
        if (!Directory.Exists(_profilesDirectory))
        {
            return [];
        }

        var profiles = new List<GameProfile>();
        foreach (var file in Directory.EnumerateFiles(_profilesDirectory, "*.json", SearchOption.TopDirectoryOnly))
        {
            var json = File.ReadAllText(file);
            var profile = JsonSerializer.Deserialize<GameProfile>(json, SerializerOptions);
            if (profile is not null)
            {
                profiles.Add(profile);
            }
        }

        return profiles.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }
}

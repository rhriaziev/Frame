using FrameForge.Infrastructure.Discovery;
using Xunit;

namespace FrameForge.Tests;

public sealed class SteamLibraryParserTests
{
    [Fact]
    public void ParseLibraryPaths_ExtractsAllUniquePaths()
    {
        var vdf = """
            "libraryfolders"
            {
            	"0"
            	{
            		"path"		"H:\\Steam"
            	}
            	"1"
            	{
            		"path"		"G:\\SteamLibrary"
            	}
            }
            """;

        var paths = SteamLibraryParser.ParseLibraryPaths(vdf);

        Assert.Equal(2, paths.Count);
        Assert.Equal(@"H:\Steam", paths[0]);
        Assert.Equal(@"G:\SteamLibrary", paths[1]);
    }

    [Fact]
    public void ParseAppManifest_ExtractsAppIdNameAndInstallDir()
    {
        var acf = """
            "AppState"
            {
            	"appid"		"1174180"
            	"name"		"Red Dead Redemption 2"
            	"installdir"		"Red Dead Redemption 2"
            }
            """;

        var manifest = SteamLibraryParser.ParseAppManifest(acf);

        Assert.NotNull(manifest);
        Assert.Equal("1174180", manifest.AppId);
        Assert.Equal("Red Dead Redemption 2", manifest.Name);
        Assert.Equal("Red Dead Redemption 2", manifest.InstallDir);
    }
}

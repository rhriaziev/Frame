using FrameForge.Core.Optimization.Adapters;
using Xunit;

namespace FrameForge.Tests;

public sealed class ConfigAdaptersTests
{
    [Fact]
    public void IniAdapter_SectionedAndFlat_ReadsAndUpdatesPreservingComments()
    {
        var adapter = new IniConfigAdapter();
        var original = "; user config\n[Rendering]\nShadowQuality=1\nUntouched=true\n";

        var read = adapter.ReadValues(original, ["Rendering/ShadowQuality", "Rendering/Missing"]);
        Assert.Equal("1", read["Rendering/ShadowQuality"]);
        Assert.False(read.ContainsKey("Rendering/Missing"));

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            ["Rendering/ShadowQuality"] = "3",
            ["Rendering/GrassDensity"] = "2400"
        });

        Assert.Contains("; user config", updated);
        Assert.Contains("ShadowQuality=3", updated);
        Assert.Contains("Untouched=true", updated);
        Assert.Contains("GrassDensity=2400", updated);
    }

    [Fact]
    public void IniAdapter_FlatFile_ReadsAndUpdatesKeys()
    {
        var adapter = new IniConfigAdapter();
        var original = "version=8\nwidth=1920\nheight=1080\nvsync=true\n";

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            ["width"] = "2560",
            ["height"] = "1440",
            ["lightFPS"] = "30"
        });

        var roundTrip = adapter.ReadValues(updated, ["version", "width", "height", "lightFPS"]);
        Assert.Equal("8", roundTrip["version"]);
        Assert.Equal("2560", roundTrip["width"]);
        Assert.Equal("1440", roundTrip["height"]);
        Assert.Equal("30", roundTrip["lightFPS"]);
    }

    [Fact]
    public void XmlAdapter_ReadsAndUpdatesElementsAndAttributes()
    {
        var adapter = new XmlConfigAdapter();
        var original = """
            <?xml version="1.0" encoding="UTF-8"?>
            <rage__fwuiSystemSettingsCollection>
              <graphics>
                <shadowQuality>kSettingLevel_Ultra</shadowQuality>
                <anisotropicFiltering value="4" />
              </graphics>
            </rage__fwuiSystemSettingsCollection>
            """;

        var read = adapter.ReadValues(original, ["graphics/shadowQuality", "graphics/anisotropicFiltering@value"]);
        Assert.Equal("kSettingLevel_Ultra", read["graphics/shadowQuality"]);
        Assert.Equal("4", read["graphics/anisotropicFiltering@value"]);

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            ["graphics/shadowQuality"] = "kSettingLevel_High",
            ["graphics/anisotropicFiltering@value"] = "16",
            ["video/vSync@value"] = "0"
        });

        var after = adapter.ReadValues(updated, ["graphics/shadowQuality", "graphics/anisotropicFiltering@value", "video/vSync@value"]);
        Assert.Equal("kSettingLevel_High", after["graphics/shadowQuality"]);
        Assert.Equal("16", after["graphics/anisotropicFiltering@value"]);
        Assert.Equal("0", after["video/vSync@value"]);
    }

    [Fact]
    public void JsonAdapter_SupportsArrayItemFilters()
    {
        var adapter = new JsonConfigAdapter();
        var original = """
            {
              "data": [
                {
                  "group_name": "/graphics/basic",
                  "options": [
                    { "name": "TextureQuality", "value": "Low" },
                    { "name": "DLSS", "value": "Off" }
                  ]
                }
              ]
            }
            """;

        var key = "data[group_name=/graphics/basic].options[name=TextureQuality].value";
        var read = adapter.ReadValues(original, [key]);
        Assert.Equal("Low", read[key]);

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            [key] = "High"
        });

        var after = adapter.ReadValues(updated, [key, "data[group_name=/graphics/basic].options[name=DLSS].value"]);
        Assert.Equal("High", after[key]);
        Assert.Equal("Off", after["data[group_name=/graphics/basic].options[name=DLSS].value"]);
    }

    [Fact]
    public void CfgAdapter_UpdatesQuotedEntriesAndPreservesUntouchedLines()
    {
        var adapter = new CfgConfigAdapter();
        var original = "graphics.fov \"75\"\ngraphics.drawdistance \"1200\"\nwater.quality \"1\"\n";

        var read = adapter.ReadValues(original, ["graphics.drawdistance", "water.quality"]);
        Assert.Equal("1200", read["graphics.drawdistance"]);
        Assert.Equal("1", read["water.quality"]);

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            ["graphics.drawdistance"] = "1500",
            ["mesh.quality"] = "75"
        });

        Assert.Contains("graphics.fov \"75\"", updated);
        Assert.Contains("graphics.drawdistance \"1500\"", updated);
        Assert.Contains("mesh.quality \"75\"", updated);
    }

    [Fact]
    public void ValveKeyValuesAdapter_UpdatesExistingAndInsertsBeforeClosingBrace()
    {
        var adapter = new ValveKeyValuesAdapter();
        var original = "\"VideoConfig\"\r\n{\r\n\t\"setting.defaultres\"\t\t\"1920\"\r\n\t\"setting.msaa_samples\"\t\t\"2\"\r\n}\r\n";

        var read = adapter.ReadValues(original, ["setting.defaultres", "setting.msaa_samples"]);
        Assert.Equal("1920", read["setting.defaultres"]);
        Assert.Equal("2", read["setting.msaa_samples"]);

        var updated = adapter.ApplyValues(original, new Dictionary<string, string>
        {
            ["setting.defaultres"] = "2560",
            ["setting.shader_detail"] = "0"
        });

        var after = adapter.ReadValues(updated, ["setting.defaultres", "setting.msaa_samples", "setting.shader_detail"]);
        Assert.Equal("2560", after["setting.defaultres"]);
        Assert.Equal("2", after["setting.msaa_samples"]);
        Assert.Equal("0", after["setting.shader_detail"]);
    }
}

using FrameForge.Core.Optimization;
using Xunit;

namespace FrameForge.Tests;

public sealed class SettingValueFormatterTests
{
    [Theory]
    [InlineData("graphics/shadowQuality", null, "—")]
    [InlineData("graphics/shadowQuality", "", "—")]
    [InlineData("graphics/shadowQuality", "kSettingLevel_Ultra", "Ultra")]
    [InlineData("graphics/shadowQuality", "kSettingLevel_High", "High")]
    [InlineData("graphics/shadowQuality", "kSettingLevel_Medium", "Medium")]
    [InlineData("graphics/shadowQuality", "kSettingLevel_Low", "Low")]
    [InlineData("advancedGraphics/motionBlur@value", "true", "On")]
    [InlineData("advancedGraphics/motionBlur@value", "False", "Off")]
    [InlineData("graphics/anisotropicFiltering@value", "8", "8x")]
    [InlineData("graphics.af", "16", "16x")]
    [InlineData("video/vSync@value", "0", "Off")]
    [InlineData("video/vSync@value", "1", "On")]
    [InlineData("graphics/dlssIndex@value", "0", "Off")]
    [InlineData("graphics/dlssIndex@value", "2", "Quality")]
    [InlineData("graphics/fsr2Index@value", "3", "Balanced")]
    [InlineData("graphics.dlss", "2", "Balanced")]
    [InlineData("graphics.shadowmode", "2", "Soft")]
    [InlineData("water.quality", "1", "Medium")]
    [InlineData("puddles", "0", "All")]
    [InlineData("video/screenWidth@value", "2560", "2560")]
    public void Format_ReturnsExpectedHumanReadableLabel(string key, string? raw, string expected)
    {
        var formatted = SettingValueFormatter.Format(key, raw);

        Assert.Equal(expected, formatted);
    }
}

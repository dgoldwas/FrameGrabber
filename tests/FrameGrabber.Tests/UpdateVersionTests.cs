namespace FrameGrabber.Tests;

/// <summary>Versions are YYYY.MM.DD.#. Releases up to 2026.12.28 left # off the first of a day, and some apps padded it.</summary>
public class UpdateVersionTests
{
    [Theory]
    [InlineData("2026.12.28.1", "2026.12.28", true)]
    [InlineData("2026.12.29.1", "2026.12.28", true)]
    [InlineData("2026.12.29.1", "2026.12.28.01", true)]
    [InlineData("2026.12.28.2", "2026.12.28.01", true)]
    [InlineData("2026.12.29.10", "2026.12.29.9", true)]
    [InlineData("2026.12.29.9", "2026.12.29.10", false)]
    [InlineData("2026.12.29.1", "2026.12.29.01", false)]
    [InlineData("2026.12.29.01", "2026.12.29.1", false)]
    [InlineData("2026.12.28", "2026.12.28.1", false)]
    public void Versions_compare_as_numbers(string candidate, string current, bool newer) =>
        Assert.Equal(newer, UpdateService.IsNewer(candidate, current));

    [Fact]
    public void A_numbered_release_is_offered_to_an_unnumbered_copy()
    {
        const string json = """{"tag_name":"v2026.12.28.1","assets":[{"name":"FrameGrabber-2026.12.28.1-Setup.exe","url":"https://example.invalid/1","size":5}]}""";
        var update = UpdateService.ParseLatestRelease(json, "2026.12.28");
        Assert.Equal("2026.12.28.1", update?.Version);
        Assert.Equal("FrameGrabber-2026.12.28.1-Setup.exe", update?.AssetName);
        Assert.Null(UpdateService.ParseLatestRelease(json, "2026.12.28.01"));
    }
}

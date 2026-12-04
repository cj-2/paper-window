namespace PaperWindow.Tests;

public class AppVersionTests
{
    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("1.2.3+abc123def", "1.2.3")]       // build metadata the SDK appends is not part of the version
    [InlineData("  1.2.3  ", "1.2.3")]
    [InlineData("1.2.3-beta.1+abc", "1.2.3-beta.1")]
    public void Normalize_drops_the_build_metadata(string raw, string expected)
    {
        Assert.Equal(expected, AppVersion.Normalize(raw));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Normalize_of_nothing_is_the_development_version(string? raw)
    {
        Assert.Equal(AppVersion.Development, AppVersion.Normalize(raw));
    }

    [Fact]
    public void Only_the_development_version_is_a_development_build()
    {
        Assert.True(AppVersion.IsDevelopment(AppVersion.Development));
        Assert.False(AppVersion.IsDevelopment("1.0.0"));
    }

    [Fact]
    public void Display_names_the_development_build_and_shows_releases_as_they_are()
    {
        Assert.Equal("1.4.0", AppVersion.Display("1.4.0"));
        Assert.Equal("desenvolvimento", AppVersion.Display(AppVersion.Development));
    }

    [Fact]
    public void The_running_assembly_has_a_version()
    {
        Assert.False(string.IsNullOrWhiteSpace(AppVersion.Current));
    }
}

using System.Text.Json.Nodes;

namespace PaperWindow.Tests;

public class TerminalThemeTests
{
    const string Original = """
        {
            "defaultProfile": "{abc}",
            "theme": "legacySystem",
            "profiles": {
                "defaults": { "colorScheme": "Dark+", "startingDirectory": null },
                "list": [ { "guid": "{abc}", "name": "Power" } ]
            }
        }
        """;

    static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;

    [Fact]
    public void Apply_writes_the_scheme_pair_and_follows_the_system_theme()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", Original);

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        var root = Read(file);
        Assert.Equal("system", (string?)root["theme"]);
        Assert.Equal("One Half Light", (string?)root["profiles"]!["defaults"]!["colorScheme"]!["light"]);
        Assert.Equal("Dark+", (string?)root["profiles"]!["defaults"]!["colorScheme"]!["dark"]);
    }

    [Fact]
    public void Apply_keeps_everything_else_in_the_file()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", Original);

        TerminalTheme.Apply("Solarized Light", "Campbell", [file]);

        var root = Read(file);
        Assert.Equal("{abc}", (string?)root["defaultProfile"]);
        Assert.Equal("Power", (string?)root["profiles"]!["list"]![0]!["name"]);
        Assert.True(root["profiles"]!["defaults"]!.AsObject().ContainsKey("startingDirectory"));
    }

    [Fact]
    public void Apply_keeps_a_backup_of_the_original_and_never_overwrites_it()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", Original);

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);
        TerminalTheme.Apply("Solarized Light", "Dark+", [file]);   // a second, different change

        Assert.Equal(Original, File.ReadAllText(file + ".bak-paperwindow"));
    }

    [Fact]
    public void Apply_does_not_rewrite_a_file_that_already_says_the_same()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", Original);
        TerminalTheme.Apply("One Half Light", "Dark+", [file]);
        var stamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(file, stamp);

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        Assert.Equal(stamp, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void Apply_replaces_a_different_pair()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", Original);
        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        TerminalTheme.Apply("Tango Light", "Vintage", [file]);

        var scheme = Read(file)["profiles"]!["defaults"]!["colorScheme"]!;
        Assert.Equal("Tango Light", (string?)scheme["light"]);
        Assert.Equal("Vintage", (string?)scheme["dark"]);
    }

    [Fact]
    public void Apply_accepts_comments_and_trailing_commas()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", """
            {
                // the terminal's own comment
                "profiles": { "defaults": {}, },
            }
            """);

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        Assert.Equal("system", (string?)Read(file)["theme"]);
    }

    [Fact]
    public void Apply_creates_the_profiles_section_when_it_is_missing()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", "{}");

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        Assert.Equal("Dark+", (string?)Read(file)["profiles"]!["defaults"]!["colorScheme"]!["dark"]);
    }

    [Fact]
    public void Apply_leaves_an_invalid_file_alone_without_throwing()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", "{ this is not json");

        TerminalTheme.Apply("One Half Light", "Dark+", [file]);

        Assert.Equal("{ this is not json", File.ReadAllText(file));
        Assert.False(File.Exists(file + ".bak-paperwindow"));
    }

    [Fact]
    public void Apply_updates_every_file_it_is_given()
    {
        using var dir = new TempDir();
        string a = dir.Create("a/settings.json", Original), b = dir.Create("b/settings.json", Original);

        TerminalTheme.Apply("One Half Light", "Dark+", [a, b]);

        Assert.Equal("system", (string?)Read(a)["theme"]);
        Assert.Equal("system", (string?)Read(b)["theme"]);
    }

    [Fact]
    public void SchemeNames_lists_the_built_in_schemes()
    {
        var names = TerminalTheme.SchemeNames([]);

        Assert.Contains("One Half Light", names);
        Assert.Contains("Dark+", names);
        Assert.Contains("Solarized Light", names);
    }

    [Fact]
    public void The_default_schemes_are_built_in_ones_the_terminal_knows()
    {
        var names = TerminalTheme.SchemeNames([]);

        Assert.Equal("Tango Light", TerminalTheme.DefaultDay);
        Assert.Equal("Tango Dark", TerminalTheme.DefaultNight);
        Assert.Contains(TerminalTheme.DefaultDay, names);
        Assert.Contains(TerminalTheme.DefaultNight, names);
    }

    [Fact]
    public void SchemeNames_adds_custom_schemes_without_duplicates()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", """
            { "schemes": [ { "name": "Meu Papel" }, { "name": "one half light" }, { "name": 5 }, {} ] }
            """);

        var names = TerminalTheme.SchemeNames([file]);

        Assert.Contains("Meu Papel", names);
        Assert.Single(names, n => string.Equals(n, "One Half Light", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SchemeNames_ignores_an_invalid_file()
    {
        using var dir = new TempDir();
        string file = dir.Create("settings.json", "{ nope");

        Assert.Contains("Dark+", TerminalTheme.SchemeNames([file]));
    }
}

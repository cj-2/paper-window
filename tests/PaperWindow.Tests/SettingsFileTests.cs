using System.Text.Json;

namespace PaperWindow.Tests;

public class SettingsFileTests
{
    static Settings ReadJson(string json)
    {
        using var dir = new TempDir();
        return Settings.Read(dir.Create("settings.json", json));
    }

    [Fact]
    public void Write_then_Read_keeps_everything()
    {
        using var dir = new TempDir();
        var s = new Settings
        {
            Enabled = false, HideTextureFromCapture = false, HideMouseFromCapture = false, ToggleHotkey = "Ctrl+Alt+F9",
            ScheduleEnabled = true, ScheduleWindowsTheme = true, DayStart = new(6, 30, 0), NightStart = new(21, 15, 0),
            ScheduleTerminalTheme = true, TerminalDayScheme = "Tango Light", TerminalNightScheme = "Vintage",
        };
        s.Profiles = [new Profile { Name = "Dia", Effect = "sepia", Brightness = 70 }, new Profile { Name = "Noite", InkTrail = true }];
        s.ActiveProfile = "Noite";
        s.DayProfile = "Dia";
        s.NightProfile = "Noite";
        string path = dir.FullPath("sub/settings.json");   // Write creates the folder

        s.Write(path);
        var back = Settings.Read(path);

        Assert.False(back.Enabled);
        Assert.False(back.HideTextureFromCapture);
        Assert.False(back.HideMouseFromCapture);
        Assert.Equal("Ctrl+Alt+F9", back.ToggleHotkey);
        Assert.True(back.ScheduleEnabled);
        Assert.True(back.ScheduleWindowsTheme);
        Assert.Equal(new TimeSpan(6, 30, 0), back.DayStart);
        Assert.Equal(new TimeSpan(21, 15, 0), back.NightStart);
        Assert.True(back.ScheduleTerminalTheme);
        Assert.Equal("Tango Light", back.TerminalDayScheme);
        Assert.Equal("Vintage", back.TerminalNightScheme);
        Assert.Equal(["Dia", "Noite"], back.Profiles.Select(p => p.Name));
        Assert.Equal("sepia", back.Profiles[0].Effect);
        Assert.Equal(70, back.Profiles[0].Brightness);
        Assert.True(back.Profiles[1].InkTrail);
        Assert.Equal("Noite", back.ActiveProfile);
        Assert.Equal("Dia", back.DayProfile);
    }

    [Fact]
    public void Write_keeps_accents_readable()
    {
        using var dir = new TempDir();
        string path = dir.FullPath("settings.json");

        new Settings().Write(path);

        Assert.Contains("Padrão", File.ReadAllText(path));
    }

    [Fact]
    public void A_file_from_before_profiles_becomes_a_single_default_profile()
    {
        var s = ReadJson("""{ "Effect": "sepia", "FilterStrength": 50 }""");

        var p = Assert.Single(s.Profiles);
        Assert.Equal("Padrão", p.Name);
        Assert.Equal("sepia", p.Effect);
        Assert.Equal(50, p.FilterStrength);
        Assert.Equal("Padrão", s.ActiveProfile);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_old_single_hide_option_is_applied_to_both_new_ones(bool hide)
    {
        var s = ReadJson($$"""{ "HideFromCapture": {{hide.ToString().ToLowerInvariant()}}, "Profiles": [{}] }""");

        Assert.Equal(hide, s.HideTextureFromCapture);
        Assert.Equal(hide, s.HideMouseFromCapture);
    }

    [Fact]
    public void The_old_hide_option_is_ignored_when_the_new_ones_exist()
    {
        var s = ReadJson("""{ "HideTextureFromCapture": true, "HideFromCapture": false, "Profiles": [{}] }""");

        Assert.True(s.HideTextureFromCapture);
        Assert.True(s.HideMouseFromCapture);   // its own default, not the old "false"
    }

    [Fact]
    public void Read_fixes_unknown_ids_and_out_of_range_values()
    {
        var s = ReadJson("""{ "Profiles": [ { "Effect": "zzz", "Texture": "zzz", "Brightness": 1, "TextureOpacity": 500 } ] }""");

        Assert.Equal("eink", s.Profiles[0].Effect);
        Assert.Equal("fibras", s.Profiles[0].Texture);
        Assert.Equal(Profile.MinBrightness, s.Profiles[0].Brightness);
        Assert.Equal(100, s.Profiles[0].TextureOpacity);
    }

    [Fact]
    public void Read_gives_duplicate_profile_names_a_suffix()
    {
        var s = ReadJson("""{ "Profiles": [ { "Name": "A" }, { "Name": "a" } ] }""");

        Assert.Equal(["A", "a (2)"], s.Profiles.Select(p => p.Name));
    }

    [Fact]
    public void Read_keeps_at_least_one_profile_and_ignores_null_ones()
    {
        Assert.Single(ReadJson("""{ "Profiles": [] }""").Profiles);
        Assert.Single(ReadJson("""{ "Profiles": [ null, {} ] }""").Profiles);
    }

    [Fact]
    public void Read_points_a_missing_active_or_scheduled_profile_at_the_first()
    {
        var s = ReadJson("""{ "ActiveProfile": "x", "DayProfile": "y", "NightProfile": "z", "Profiles": [ { "Name": "A" }, { "Name": "B" } ] }""");

        Assert.Equal("A", s.ActiveProfile);
        Assert.Equal("A", s.DayProfile);
        Assert.Equal("A", s.NightProfile);
    }

    [Fact]
    public void Read_replaces_an_invalid_hotkey_but_keeps_an_empty_one()
    {
        Assert.Equal("Ctrl+Alt+Win+P", ReadJson("""{ "ToggleHotkey": "banana", "Profiles": [{}] }""").ToggleHotkey);
        Assert.Equal("", ReadJson("""{ "ToggleHotkey": "", "Profiles": [{}] }""").ToggleHotkey);
    }

    [Fact]
    public void Read_drops_the_seconds_of_the_schedule_times()
    {
        var s = ReadJson("""{ "DayStart": "07:30:45", "Profiles": [{}] }""");

        Assert.Equal(new TimeSpan(7, 30, 0), s.DayStart);
    }

    [Fact]
    public void Read_gives_blank_terminal_schemes_their_defaults()
    {
        var s = ReadJson("""{ "TerminalDayScheme": "  ", "TerminalNightScheme": "", "Profiles": [{}] }""");

        Assert.Equal("Tango Light", s.TerminalDayScheme);
        Assert.Equal("Tango Dark", s.TerminalNightScheme);
    }

    [Fact]
    public void Read_throws_on_invalid_json()
    {
        using var dir = new TempDir();

        Assert.ThrowsAny<JsonException>(() => Settings.Read(dir.Create("settings.json", "{ nope")));
    }

    [Fact]
    public void Read_throws_on_an_empty_document()
    {
        using var dir = new TempDir();

        Assert.Throws<JsonException>(() => Settings.Read(dir.Create("settings.json", "null")));
    }
}

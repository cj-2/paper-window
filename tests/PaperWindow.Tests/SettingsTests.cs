namespace PaperWindow.Tests;

public class SettingsTests
{
    static Settings WithProfiles(params string[] names)
    {
        var s = new Settings { Profiles = names.Select(n => new Profile { Name = n }).ToList() };
        s.ActiveProfile = names[0];
        s.DayProfile = s.NightProfile = names[0];
        return s;
    }

    // ---- Day / night ----

    [Theory]
    [InlineData("12:00", false)]
    [InlineData("07:00", false)]   // the day starts at its start time
    [InlineData("06:59", true)]
    [InlineData("19:00", true)]    // the night starts at its start time
    [InlineData("23:59", true)]
    [InlineData("00:00", true)]
    [InlineData("03:00", true)]
    public void IsNight_with_the_default_hours_crosses_midnight(string time, bool night)
    {
        var s = new Settings();   // day 07:00, night 19:00

        Assert.Equal(night, s.IsNight(TimeSpan.Parse(time)));
    }

    [Theory]
    [InlineData("00:30", false)]
    [InlineData("01:00", true)]
    [InlineData("06:59", true)]
    [InlineData("07:00", false)]
    [InlineData("20:00", false)]
    public void IsNight_when_the_night_does_not_cross_midnight(string time, bool night)
    {
        var s = new Settings { NightStart = new(1, 0, 0), DayStart = new(7, 0, 0) };

        Assert.Equal(night, s.IsNight(TimeSpan.Parse(time)));
    }

    [Fact]
    public void IsNight_is_never_true_when_both_times_are_equal()
    {
        var s = new Settings { DayStart = new(8, 0, 0), NightStart = new(8, 0, 0) };

        for (int h = 0; h < 24; h++) Assert.False(s.IsNight(new TimeSpan(h, 0, 0)));
    }

    [Fact]
    public void ScheduledProfile_is_null_when_the_schedule_is_off()
    {
        var s = WithProfiles("Dia", "Noite");

        Assert.Null(s.ScheduledProfile(new TimeSpan(12, 0, 0)));
    }

    [Fact]
    public void ScheduledProfile_follows_the_period()
    {
        var s = WithProfiles("Dia", "Noite");
        s.ScheduleEnabled = true;
        s.DayProfile = "Dia";
        s.NightProfile = "Noite";

        Assert.Equal("Dia", s.ScheduledProfile(new TimeSpan(12, 0, 0)));
        Assert.Equal("Noite", s.ScheduledProfile(new TimeSpan(22, 0, 0)));
    }

    // ---- Draft ----

    [Fact]
    public void Shown_is_the_saved_profile_until_something_is_edited()
    {
        var s = new Settings();

        Assert.Same(s.Current, s.Shown);
        Assert.False(s.HasUnsavedChanges);
    }

    [Fact]
    public void EditDraft_changes_what_is_shown_but_not_the_saved_profile()
    {
        var s = new Settings();

        s.EditDraft(p => p.Brightness = 50);

        Assert.Equal(50, s.Shown.Brightness);
        Assert.Equal(100, s.Current.Brightness);
        Assert.True(s.HasUnsavedChanges);
    }

    [Fact]
    public void Editing_back_to_the_saved_value_is_no_longer_an_unsaved_change()
    {
        var s = new Settings();

        s.EditDraft(p => p.Brightness = 50);
        s.EditDraft(p => p.Brightness = 100);

        Assert.False(s.HasUnsavedChanges);
    }

    [Fact]
    public void SaveDraft_stores_the_edits_in_the_profile_and_clears_the_draft()
    {
        var s = new Settings();
        s.EditDraft(p => p.Effect = "sepia");

        s.SaveDraft();

        Assert.Equal("sepia", s.Current.Effect);
        Assert.Null(s.Draft);
        Assert.False(s.HasUnsavedChanges);
    }

    [Fact]
    public void DiscardDraft_gives_back_the_saved_look()
    {
        var s = new Settings();
        s.EditDraft(p => p.Effect = "sepia");

        s.DiscardDraft();

        Assert.Equal("eink", s.Shown.Effect);
        Assert.Null(s.Draft);
    }

    [Fact]
    public void Current_falls_back_to_the_first_profile_when_the_active_one_is_missing()
    {
        var s = WithProfiles("A", "B");
        s.ActiveProfile = "nao-existe";

        Assert.Equal("A", s.Current.Name);
    }

    // ---- Profiles ----

    [Fact]
    public void UniqueName_adds_a_counter_to_a_taken_name_ignoring_case()
    {
        var s = WithProfiles("Padrão", "Padrão (2)");

        Assert.Equal("Livre", s.UniqueName("Livre"));
        Assert.Equal("Padrão (3)", s.UniqueName("Padrão"));
        Assert.Equal("padrão (3)", s.UniqueName("padrão"));
    }

    [Fact]
    public void UniqueName_uses_a_default_for_a_blank_name_and_trims()
    {
        var s = WithProfiles("A");

        Assert.Equal("Perfil", s.UniqueName("   "));
        Assert.Equal("B", s.UniqueName("  B  "));
    }

    [Fact]
    public void UniqueName_lets_a_profile_keep_its_own_name()
    {
        var s = WithProfiles("A", "B");

        Assert.Equal("A", s.UniqueName("A", except: s.Profiles[0]));
    }

    [Fact]
    public void AddProfile_adds_an_independent_copy_and_makes_it_active()
    {
        var s = WithProfiles("A");
        s.Profiles[0].Effect = "sepia";

        var added = s.AddProfile("A", s.Profiles[0]);
        added.Effect = "kraft";

        Assert.Equal("A (2)", added.Name);
        Assert.Equal("A (2)", s.ActiveProfile);
        Assert.Equal("sepia", s.Profiles[0].Effect);
        Assert.Equal(2, s.Profiles.Count);
    }

    [Fact]
    public void RenameProfile_updates_the_active_and_scheduled_names()
    {
        var s = WithProfiles("Dia", "Noite");
        s.ActiveProfile = "Noite";
        s.DayProfile = "Dia";
        s.NightProfile = "Noite";

        bool ok = s.RenameProfile(s.Profiles[1], "Madrugada");

        Assert.True(ok);
        Assert.Equal("Madrugada", s.ActiveProfile);
        Assert.Equal("Madrugada", s.NightProfile);
        Assert.Equal("Dia", s.DayProfile);
    }

    [Fact]
    public void RenameProfile_refuses_an_empty_or_taken_name()
    {
        var s = WithProfiles("A", "B");

        Assert.False(s.RenameProfile(s.Profiles[1], "  "));
        Assert.False(s.RenameProfile(s.Profiles[1], "a"));
        Assert.Equal("B", s.Profiles[1].Name);
    }

    [Fact]
    public void RenameProfile_accepts_the_profiles_own_name()
    {
        var s = WithProfiles("A", "B");

        Assert.True(s.RenameProfile(s.Profiles[0], "A"));
    }

    [Fact]
    public void DeleteProfile_keeps_at_least_one_profile()
    {
        var s = WithProfiles("A");

        Assert.False(s.DeleteProfile(s.Profiles[0]));
        Assert.Single(s.Profiles);
    }

    [Fact]
    public void DeleteProfile_moves_the_active_and_scheduled_profiles_to_the_first()
    {
        var s = WithProfiles("A", "B");
        s.ActiveProfile = "B";
        s.NightProfile = "B";

        bool ok = s.DeleteProfile(s.Profiles[1]);

        Assert.True(ok);
        Assert.Equal("A", s.ActiveProfile);
        Assert.Equal("A", s.NightProfile);
    }

    // ---- Import ----

    static Settings Imported(string active, params Profile[] profiles) =>
        new() { Profiles = profiles.ToList(), ActiveProfile = active };

    [Fact]
    public void ImportProfiles_adds_new_profiles_and_activates_the_files_active_one()
    {
        var s = new Settings();
        var file = Imported("Noite", new Profile(), new Profile { Name = "Noite", Effect = "sepia" });

        int added = s.ImportProfiles(file);

        Assert.Equal(1, added);
        Assert.Equal(2, s.Profiles.Count);
        Assert.Equal("Noite", s.ActiveProfile);
        Assert.Equal("sepia", s.Profiles[1].Effect);
    }

    [Fact]
    public void ImportProfiles_skips_identical_profiles()
    {
        var s = new Settings();

        int added = s.ImportProfiles(Imported("Padrão", new Profile()));

        Assert.Equal(0, added);
        Assert.Single(s.Profiles);
    }

    [Fact]
    public void ImportProfiles_gives_a_suffix_to_a_name_with_a_different_look()
    {
        var s = new Settings();

        int added = s.ImportProfiles(Imported("Padrão", new Profile { Effect = "jornal" }));

        Assert.Equal(1, added);
        Assert.Equal("Padrão (2)", s.Profiles[1].Name);
        Assert.Equal("Padrão (2)", s.ActiveProfile);
        Assert.Equal("eink", s.Profiles[0].Effect);   // the existing profile is untouched
    }

    [Fact]
    public void ImportProfiles_does_not_change_the_general_options()
    {
        var s = new Settings { HideTextureFromCapture = false, ToggleHotkey = "Ctrl+Alt+F1" };
        var file = Imported("Padrão", new Profile());
        file.HideTextureFromCapture = true;
        file.ToggleHotkey = "Ctrl+Alt+F9";

        s.ImportProfiles(file);

        Assert.False(s.HideTextureFromCapture);
        Assert.Equal("Ctrl+Alt+F1", s.ToggleHotkey);
    }

    [Fact]
    public void Defaults_of_the_general_options()
    {
        var s = new Settings();

        Assert.True(s.Enabled);
        Assert.True(s.HideTextureFromCapture);
        Assert.False(s.HideMouseFromCapture);
        Assert.Equal("Ctrl+Alt+Win+P", s.ToggleHotkey);
        Assert.False(s.ScheduleEnabled);
        Assert.False(s.ScheduleWindowsTheme);
        Assert.False(s.ScheduleTerminalTheme);
        Assert.Equal(new TimeSpan(7, 0, 0), s.DayStart);
        Assert.Equal(new TimeSpan(19, 0, 0), s.NightStart);
        Assert.Equal("Tango Light", s.TerminalDayScheme);
        Assert.Equal("Tango Dark", s.TerminalNightScheme);
    }
}

namespace PaperWindow.Tests;

public class UpdateCheckerTests
{
    const string Release = """{ "tag_name": "v1.2.0", "html_url": "https://github.com/cj-2/paper-window/releases/tag/v1.2.0" }""";

    static UpdateChecker Checker(string current, string json) => new(current, _ => Task.FromResult(json));

    // ---- Versions ----

    [Theory]
    [InlineData("v1.2.3", 1, 2, 3)]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("V2.0.1", 2, 0, 1)]
    [InlineData("1.2", 1, 2, 0)]                  // missing patch counts as 0
    [InlineData("1.2.3-beta.1", 1, 2, 3)]
    [InlineData("1.2.3+abc", 1, 2, 3)]
    [InlineData("1.2.3.4", 1, 2, 3)]              // only major.minor.patch matter
    public void Versions_are_read_from_tags(string text, int major, int minor, int patch)
    {
        Assert.True(UpdateChecker.TryParseVersion(text, out var v));
        Assert.Equal(new Version(major, minor, patch), v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("latest")]
    [InlineData("v")]
    [InlineData("1")]
    [InlineData("a.b.c")]
    [InlineData("1.x.3")]
    public void Garbage_is_not_a_version(string text)
    {
        Assert.False(UpdateChecker.TryParseVersion(text, out _));
    }

    [Theory]
    [InlineData("1.0.0", "v1.0.1", true)]
    [InlineData("1.0.0", "v1.1.0", true)]
    [InlineData("1.9.9", "v2.0.0", true)]
    [InlineData("1.0.0", "v1.0.0", false)]
    [InlineData("1.2.0", "v1.1.9", false)]
    [InlineData("1.0", "v1.0.0", false)]          // 1.0 and 1.0.0 are the same version
    [InlineData("1.10.0", "v1.9.0", false)]       // compared as numbers, not text
    [InlineData("1.9.0", "v1.10.0", true)]
    public void A_release_is_newer_only_when_its_version_is_higher(string current, string latest, bool newer)
    {
        Assert.Equal(newer, UpdateChecker.IsNewer(current, latest));
    }

    [Fact]
    public void An_unreadable_version_is_never_newer()
    {
        Assert.False(UpdateChecker.IsNewer("1.0.0", "nightly"));
        Assert.False(UpdateChecker.IsNewer("banana", "v2.0.0"));
    }

    [Fact]
    public void A_development_build_is_never_told_to_update()
    {
        Assert.False(UpdateChecker.IsNewer(AppVersion.Development, "v9.9.9"));
    }

    // ---- GitHub response ----

    [Fact]
    public void The_release_is_read_from_the_github_response()
    {
        Assert.True(UpdateChecker.TryParseRelease(Release, out var version, out var url));

        Assert.Equal("1.2.0", version);
        Assert.Equal("https://github.com/cj-2/paper-window/releases/tag/v1.2.0", url);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ nope")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{ "tag_name": "v1.0.0" }""")]                                                // no page to open
    [InlineData("""{ "tag_name": "nightly", "html_url": "https://github.com/a/b" }""")]         // not a version
    [InlineData("""{ "tag_name": 5, "html_url": "https://github.com/a/b" }""")]
    [InlineData("""{ "tag_name": "v1.0.0", "html_url": "https://evil.example/x" }""")]          // only GitHub pages are trusted
    [InlineData("""{ "tag_name": "v1.0.0", "html_url": "http://github.com/a/b" }""")]           // https only
    public void A_response_without_a_usable_release_is_rejected(string json)
    {
        Assert.False(UpdateChecker.TryParseRelease(json, out _, out _));
    }

    [Theory]
    [InlineData("https://github.com/cj-2/paper-window/releases", true)]
    [InlineData("https://github.com.evil.example/x", false)]
    [InlineData("https://github.com", false)]
    [InlineData("file:///C:/Windows/System32/calc.exe", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_github_https_pages_are_safe_to_open(string? url, bool safe)
    {
        Assert.Equal(safe, UpdateChecker.IsSafeUrl(url));
    }

    // ---- Check ----

    [Fact]
    public async Task A_newer_release_is_reported_as_available()
    {
        var r = await Checker("1.0.0", Release).CheckAsync();

        Assert.Equal(UpdateStatus.Available, r.Status);
        Assert.Equal("1.2.0", r.Version);
        Assert.Equal("https://github.com/cj-2/paper-window/releases/tag/v1.2.0", r.Url);
    }

    [Theory]
    [InlineData("1.2.0")]
    [InlineData("1.3.0")]
    public async Task The_same_or_a_newer_version_is_up_to_date(string current)
    {
        var r = await Checker(current, Release).CheckAsync();

        Assert.Equal(UpdateStatus.UpToDate, r.Status);
        Assert.Equal("1.2.0", r.Version);
    }

    [Fact]
    public async Task A_development_build_says_so_and_still_reports_the_latest_release()
    {
        var r = await Checker(AppVersion.Development, Release).CheckAsync();

        Assert.Equal(UpdateStatus.Development, r.Status);
        Assert.Equal("1.2.0", r.Version);
    }

    [Fact]
    public async Task A_network_failure_is_a_failed_check_not_an_exception()
    {
        var checker = new UpdateChecker("1.0.0", _ => throw new HttpRequestException("sem rede"));

        var r = await checker.CheckAsync();

        Assert.Equal(UpdateStatus.Failed, r.Status);
        Assert.Null(r.Version);
    }

    [Fact]
    public async Task A_repository_without_releases_is_not_a_failure()
    {
        // GitHub answers 404 for "latest release" until the first release is published.
        var checker = new UpdateChecker("1.0.0", _ => throw new HttpRequestException("404", null, System.Net.HttpStatusCode.NotFound));

        var r = await checker.CheckAsync();

        Assert.Equal(UpdateStatus.NoRelease, r.Status);
        Assert.Null(r.Version);
    }

    [Fact]
    public async Task Other_http_errors_are_still_failures()
    {
        var checker = new UpdateChecker("1.0.0", _ => throw new HttpRequestException("403", null, System.Net.HttpStatusCode.Forbidden));

        Assert.Equal(UpdateStatus.Failed, (await checker.CheckAsync()).Status);
    }

    [Fact]
    public async Task A_timeout_is_a_failed_check()
    {
        var checker = new UpdateChecker("1.0.0", _ => throw new TaskCanceledException());

        Assert.Equal(UpdateStatus.Failed, (await checker.CheckAsync()).Status);
    }

    [Fact]
    public async Task An_unreadable_response_is_a_failed_check()
    {
        Assert.Equal(UpdateStatus.Failed, (await Checker("1.0.0", "<html>rate limited</html>").CheckAsync()).Status);
    }

    // ---- How often ----

    static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void It_never_checks_when_the_option_is_off()
    {
        Assert.False(UpdateChecker.ShouldCheck(false, null, Now));
        Assert.False(UpdateChecker.ShouldCheck(false, Now.AddDays(-30), Now));
    }

    [Fact]
    public void It_checks_when_it_has_never_checked()
    {
        Assert.True(UpdateChecker.ShouldCheck(true, null, Now));
    }

    [Theory]
    [InlineData(-1, false)]       // checked a minute ago
    [InlineData(-60 * 23, false)]
    [InlineData(-60 * 24, true)]  // a full day ago
    [InlineData(-60 * 24 * 7, true)]
    public void It_checks_at_most_once_a_day(int minutesAgo, bool check)
    {
        Assert.Equal(check, UpdateChecker.ShouldCheck(true, Now.AddMinutes(minutesAgo), Now));
    }

    [Fact]
    public void A_last_check_in_the_future_does_not_block_checking_forever()
    {
        // e.g. the clock was wrong when it was saved
        Assert.True(UpdateChecker.ShouldCheck(true, Now.AddDays(3), Now));
    }

    [Theory]
    [InlineData("1.2.0", null, true)]
    [InlineData("1.2.0", "", true)]
    [InlineData("1.2.0", "1.1.0", true)]
    [InlineData("1.2.0", "1.2.0", false)]   // already told the user about this one
    public void The_user_is_told_once_per_release(string latest, string? lastNotified, bool notify)
    {
        Assert.Equal(notify, UpdateChecker.ShouldNotify(latest, lastNotified));
    }
}

public class UpdateSettingsTests
{
    [Fact]
    public void Update_checking_is_on_by_default_and_nothing_was_checked_yet()
    {
        var s = new Settings();

        Assert.True(s.CheckForUpdates);
        Assert.Null(s.LastUpdateCheck);
        Assert.Equal("", s.LastNotifiedVersion);
    }

    [Fact]
    public void The_update_state_survives_a_save()
    {
        using var dir = new TempDir();
        var s = new Settings
        {
            CheckForUpdates = false,
            LastUpdateCheck = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc),
            LastNotifiedVersion = "1.2.0",
        };
        string path = dir.FullPath("settings.json");

        s.Write(path);
        var back = Settings.Read(path);

        Assert.False(back.CheckForUpdates);
        Assert.Equal(new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc), back.LastUpdateCheck);
        Assert.Equal("1.2.0", back.LastNotifiedVersion);
    }

    [Fact]
    public void Importing_a_file_does_not_touch_the_update_state()
    {
        var mine = new Settings { LastNotifiedVersion = "1.2.0" };
        var file = new Settings { LastNotifiedVersion = "", CheckForUpdates = false };

        mine.ImportProfiles(file);

        Assert.True(mine.CheckForUpdates);
        Assert.Equal("1.2.0", mine.LastNotifiedVersion);
    }
}

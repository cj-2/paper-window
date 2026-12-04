using System.Net.Http.Headers;
using System.Text.Json;

namespace PaperWindow;

internal enum UpdateStatus { UpToDate, Available, Development, NoRelease, Failed }

/// <summary>The outcome of a check. <see cref="Version"/> and <see cref="Url"/> are the latest release's, when it could be read.</summary>
internal sealed record UpdateResult(UpdateStatus Status, string? Version = null, string? Url = null);

/// <summary>
/// Asks GitHub for the latest release and says whether it is newer than the running version. It only reads and never
/// installs anything. The request carries no user data (just the app name and version in the User-Agent).
/// The download itself is a Fetch function so tests can answer without the network.
/// </summary>
internal sealed class UpdateChecker
{
    public const string Repo = "cj-2/paper-window";
    public static string LatestUrl => $"https://api.github.com/repos/{Repo}/releases/latest";
    const string PageHost = "https://github.com/";

    static readonly TimeSpan MinInterval = TimeSpan.FromHours(24);
    static readonly HttpClient Http = CreateClient();

    readonly string _current;
    readonly Func<CancellationToken, Task<string>> _fetch;

    public UpdateChecker(string current, Func<CancellationToken, Task<string>> fetch)
    {
        _current = current;
        _fetch = fetch;
    }

    /// <summary>A checker that really asks GitHub.</summary>
    public static UpdateChecker ForGitHub(string current) => new(current, ct => Http.GetStringAsync(LatestUrl, ct));

    public async Task<UpdateResult> CheckAsync(CancellationToken cancel = default)
    {
        string json;
        try
        {
            json = await _fetch(cancel);
        }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new UpdateResult(UpdateStatus.NoRelease);   // GitHub answers 404 until the first release exists
        }
        catch (Exception)   // no network, DNS, timeout, HTTP error: whatever it was, the check just did not happen
        {
            return new UpdateResult(UpdateStatus.Failed);
        }
        if (!TryParseRelease(json, out string version, out string url)) return new UpdateResult(UpdateStatus.Failed);

        var status = AppVersion.IsDevelopment(_current) ? UpdateStatus.Development
            : IsNewer(_current, version) ? UpdateStatus.Available
            : UpdateStatus.UpToDate;
        return new UpdateResult(status, version, url);
    }

    /// <summary>Whether <paramref name="latest"/> (a tag such as "v1.2.0") is higher than <paramref name="current"/>. Never for a development build.</summary>
    public static bool IsNewer(string current, string latest) =>
        !AppVersion.IsDevelopment(current)
        && TryParseVersion(current, out var now) && TryParseVersion(latest, out var next) && next > now;

    /// <summary>Reads "v1.2.3", "1.2.3-beta.1" or "1.2" as major.minor.patch; anything else is not a version.</summary>
    public static bool TryParseVersion(string? text, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(text)) return false;
        string s = text.Trim().TrimStart('v', 'V');
        int cut = s.IndexOfAny(['-', '+']);
        if (cut >= 0) s = s[..cut];
        if (!Version.TryParse(s, out var parsed)) return false;
        version = new Version(parsed.Major, parsed.Minor, Math.Max(0, parsed.Build));
        return true;
    }

    /// <summary>Reads the tag and the page of a GitHub "latest release" response. Only https://github.com pages are accepted.</summary>
    public static bool TryParseRelease(string json, out string version, out string url)
    {
        version = url = "";
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) return false;
            if (!doc.RootElement.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String) return false;
            if (!doc.RootElement.TryGetProperty("html_url", out var page) || page.ValueKind != JsonValueKind.String) return false;
            if (!TryParseVersion(tag.GetString(), out var parsed) || !IsSafeUrl(page.GetString())) return false;
            version = parsed.ToString(3);
            url = page.GetString()!;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>The page is opened in the user's browser, so only GitHub pages over https are allowed.</summary>
    public static bool IsSafeUrl(string? url) =>
        url != null && url.Length > PageHost.Length && url.StartsWith(PageHost, StringComparison.OrdinalIgnoreCase);

    /// <summary>At most one automatic check a day, and none when the option is off.</summary>
    public static bool ShouldCheck(bool enabled, DateTime? lastCheckUtc, DateTime nowUtc) =>
        enabled && (lastCheckUtc is not { } last || last > nowUtc || nowUtc - last >= MinInterval);

    /// <summary>The user is told about each release once.</summary>
    public static bool ShouldNotify(string latestVersion, string? lastNotified) =>
        !string.Equals(latestVersion, lastNotified, StringComparison.Ordinal);

    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.TryParseAdd("PaperWindow/" + AppVersion.Current);
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }
}

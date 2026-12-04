using System.Reflection;

namespace PaperWindow;

/// <summary>
/// The version of the running program. Releases get it from the git tag (the release workflow passes <c>-p:Version</c>);
/// any other build is the development version, which never asks to be updated.
/// </summary>
internal static class AppVersion
{
    public const string Development = "0.0.0-dev";

    /// <summary>"1.2.3" for a release, <see cref="Development"/> for local builds.</summary>
    public static string Current { get; } = Normalize(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    /// <summary>Drops the "+commit" build metadata the SDK appends to the informational version.</summary>
    internal static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Development;
        string version = raw.Trim();
        int plus = version.IndexOf('+');
        return plus >= 0 ? version[..plus] : version;
    }

    public static bool IsDevelopment(string version) => version == Development;

    /// <summary>The text shown to the user.</summary>
    public static string Display(string version) => IsDevelopment(version) ? "desenvolvimento" : version;
}

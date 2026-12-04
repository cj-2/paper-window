using System.Text.Json;
using System.Text.Json.Nodes;

namespace PaperWindow;

/// <summary>
/// Makes Windows Terminal follow the Windows light/dark mode: writes <c>"theme": "system"</c> and a light/dark pair of
/// color schemes into the terminal's settings.json. The terminal watches the file and reloads it by itself, and then
/// switches schemes whenever Windows changes mode, so this only has to run when the user's choice changes.
/// </summary>
internal static class TerminalTheme
{
    public const string DefaultDay = "Tango Light", DefaultNight = "Tango Dark";

    // The schemes that ship with Windows Terminal; the user's own are read from the "schemes" list of the file.
    static readonly string[] BuiltIn =
    [
        "Campbell", "Campbell Powershell", "Dark+", "One Half Dark", "One Half Light",
        "Solarized Dark", "Solarized Light", "Tango Dark", "Tango Light", "Vintage",
    ];

    static readonly JsonDocumentOptions ReadOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>settings.json of every Windows Terminal flavor installed for the user (Store, Preview, unpackaged).</summary>
    static IEnumerable<string> SettingsFiles()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] candidates =
        [
            Path.Combine(local, "Packages", "Microsoft.WindowsTerminal_8wekyb3d8bbwe", "LocalState", "settings.json"),
            Path.Combine(local, "Packages", "Microsoft.WindowsTerminalPreview_8wekyb3d8bbwe", "LocalState", "settings.json"),
            Path.Combine(local, "Microsoft", "Windows Terminal", "settings.json"),
        ];
        return candidates.Where(File.Exists);
    }

    public static bool IsInstalled => SettingsFiles().Any();

    /// <summary>Built-in schemes plus the custom ones defined in the terminal's settings.</summary>
    public static List<string> SchemeNames() => SchemeNames(SettingsFiles());

    /// <summary>Same, reading the custom schemes from the given settings files.</summary>
    internal static List<string> SchemeNames(IEnumerable<string> files)
    {
        var names = BuiltIn.ToList();
        foreach (string file in files)
        {
            try
            {
                if (Parse(file)?["schemes"] is not JsonArray schemes) continue;
                foreach (var scheme in schemes)
                    if (Text(scheme?["name"]) is { Length: > 0 } name && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                        names.Add(name);
            }
            catch (Exception e) when (IsFileError(e)) { }
        }
        return names;
    }

    /// <summary>
    /// Sets the light/dark scheme pair as the default for every profile and the terminal's own theme to follow Windows.
    /// Leaves a file alone when it already says so. Keeps one backup (settings.json.bak-paperwindow) of the original.
    /// Profiles that set their own colorScheme are not touched, so they keep it.
    /// </summary>
    public static void Apply(string day, string night) => Apply(day, night, SettingsFiles());

    /// <summary>Same, on the given settings files (tests pass temporary ones; the app passes the real ones).</summary>
    internal static void Apply(string day, string night, IEnumerable<string> files)
    {
        foreach (string file in files.ToList())
        {
            try
            {
                if (Parse(file) is not JsonObject root) continue;
                var profiles = root["profiles"] as JsonObject ?? (JsonObject)(root["profiles"] = new JsonObject())!;
                var defaults = profiles["defaults"] as JsonObject ?? (JsonObject)(profiles["defaults"] = new JsonObject())!;

                bool same = defaults["colorScheme"] is JsonObject pair && Text(pair["light"]) == day && Text(pair["dark"]) == night
                            && Text(root["theme"]) == "system";
                if (same) continue;

                defaults["colorScheme"] = new JsonObject { ["light"] = day, ["dark"] = night };
                root["theme"] = "system";

                string backup = file + ".bak-paperwindow";
                if (!File.Exists(backup)) File.Copy(file, backup);
                File.WriteAllText(file, root.ToJsonString(new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                }));
            }
            catch (Exception e) when (IsFileError(e)) { }   // an unreadable or invalid file is the terminal's to report
        }
    }

    static JsonNode? Parse(string path) => JsonNode.Parse(File.ReadAllText(path), documentOptions: ReadOptions);

    static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s : null;

    static bool IsFileError(Exception e) =>
        e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or InvalidCastException;
}

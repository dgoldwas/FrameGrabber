using System.IO;
using System.Text.Json;

namespace FrameGrabber;

/// <summary>What FrameGrabber remembers between launches, kept per Windows user in %LOCALAPPDATA%\FrameGrabber\settings.json (see <see cref="AppPaths"/>).</summary>
public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";
    public string Accent { get; set; } = "Butter";
    public string? ExportFolder { get; set; }

    static string FilePath => Path.Combine(AppPaths.Data, "settings.json");

    // The settings used instead when settings.json couldn't be read; null once the ones in the file are known.
    AppSettings? unread;

    public static AppSettings Load()
    {
        AppSettings settings;
        bool failed = false;
        try
        {
            settings = BusyFile.Retry(ReadFile) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            settings = new();
            failed = true;
        }

        // Earlier versions kept only the export folder, in a file of its own.
        if (settings.ExportFolder is null)
        {
            var legacy = Path.Combine(AppPaths.Data, "export-folder.txt");
            try
            {
                if (File.Exists(legacy)) settings.ExportFolder = File.ReadAllText(legacy).Trim();
            }
            catch { }
        }
        if (failed) settings.unread = new() { Theme = settings.Theme, Accent = settings.Accent, ExportFolder = settings.ExportFolder };
        return settings;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.Data);
            BusyFile.Retry(() =>
            {
                // Defaults never replace settings that couldn't be read: only what was changed since goes into the file.
                if (unread is { } before && ReadFile() is { } kept)
                {
                    if (Theme == before.Theme) Theme = kept.Theme;
                    if (Accent == before.Accent) Accent = kept.Accent;
                    if (ExportFolder == before.ExportFolder) ExportFolder = kept.ExportFolder;
                }
                unread = null;
                BusyFile.Replace(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
                return true;
            });
        }
        catch { }
    }

    /// <summary>What is in settings.json, or null if there is no such file or it is damaged. Throws while another program holds it.</summary>
    static AppSettings? ReadFile()
    {
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)); }
        catch (Exception ex) when (ex is JsonException or FileNotFoundException or DirectoryNotFoundException) { return null; }
    }
}

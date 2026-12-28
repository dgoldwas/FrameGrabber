using System.IO;

namespace FrameGrabber;

/// <summary>
/// The folders FrameGrabber keeps its own files in. Setting FRAMEGRABBER_DATA to another folder moves all of them there, for
/// trying a build without touching the installed copy's settings; automatic update checks are then off.
/// </summary>
public static class AppPaths
{
    public const string Variable = "FRAMEGRABBER_DATA";

    /// <summary>The user's own folders, whatever FRAMEGRABBER_DATA says.</summary>
    public static readonly string RealData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FrameGrabber");
    public static readonly string RealUpdates = Path.Combine(Path.GetTempPath(), "FrameGrabber-Update");
    public static readonly string RealPictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

    private static string? Elsewhere => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } folder ? Path.GetFullPath(folder) : null;

    public static bool IsThrowaway => Elsewhere is { } folder && !IsIn(folder, RealData);

    /// <summary>Holds settings.json and windows.json, and the tools of a build that carries its own FFmpeg.</summary>
    public static string Data => Checked(Elsewhere ?? RealData);

    /// <summary>Where a downloaded installer and the helper that runs it are kept.</summary>
    public static string Updates => Checked(Elsewhere is { } folder ? Path.Combine(folder, "updates") : RealUpdates);

    /// <summary>Where PNGs go until another folder is chosen.</summary>
    public static string Exports => Checked(Elsewhere is { } folder ? Path.Combine(folder, "exports") : RealPictures);

    /// <summary>Whether <paramref name="path"/> is one of the user's own folders above or inside one.</summary>
    public static bool IsReal(string path) => IsIn(path, RealData) || IsIn(path, RealUpdates) || IsIn(path, RealPictures);

    // A test can never read or write the user's own files, whatever it forgot to set.
    private static string Checked(string path) => App.Hosted && IsReal(path)
        ? throw new InvalidOperationException($"Refused: {path} is the user's own folder. Set {Variable} to a throwaway one.")
        : path;

    private static bool IsIn(string path, string folder)
    {
        if (folder.Length == 0) return false;
        static string Whole(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p)) + Path.DirectorySeparatorChar;
        return Whole(path).StartsWith(Whole(folder), StringComparison.OrdinalIgnoreCase);
    }
}

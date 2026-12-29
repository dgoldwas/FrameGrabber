using System.IO;

namespace FrameGrabber;

/// <summary>For FrameGrabber's own small files, which another program such as a backup or virus scanner may hold for a moment.</summary>
internal static class BusyFile
{
    /// <summary>Runs <paramref name="action"/>, trying again for about 180 ms while a file is held. After that the exception is thrown.</summary>
    public static T Retry<T>(Func<T> action)
    {
        for (int attempt = 0; ; attempt++)
        {
            try { return action(); }
            catch (Exception ex) when (attempt < 9 && ex is (IOException or UnauthorizedAccessException)) { Thread.Sleep(20); }
        }
    }

    /// <summary>Writes the text beside the file and swaps it in, so a crash can't leave half of it.</summary>
    public static void Replace(string path, string text)
    {
        string temp = path + ".tmp";
        File.WriteAllText(temp, text);
        File.Move(temp, path, overwrite: true);
    }
}

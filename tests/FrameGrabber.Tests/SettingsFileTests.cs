namespace FrameGrabber.Tests;

/// <summary>settings.json while another program, such as a backup or virus scanner, has it open.</summary>
[Collection("ui")]
public class SettingsFileTests : IDisposable
{
    private static readonly string FilePath = Path.Combine(AppPaths.Data, "settings.json");

    public SettingsFileTests()
    {
        Directory.CreateDirectory(AppPaths.Data);
        new AppSettings { Theme = "Light", Accent = "Rose", ExportFolder = @"X:\Frames" }.Save();
    }

    public void Dispose() => File.Delete(FilePath);

    private static void Is(AppSettings s, string theme, string accent, string? folder) => Assert.Equal((theme, accent, folder), (s.Theme, s.Accent, s.ExportFolder));

    private static AppSettings LoadWhileHeld()
    {
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None)) return AppSettings.Load();
    }

    private static void HeldBriefly(FileShare share, Action act)
    {
        var held = File.Open(FilePath, FileMode.Open, FileAccess.Read, share);
        var release = new Thread(() => { Thread.Sleep(60); held.Dispose(); });
        release.Start();
        try { act(); }
        finally { release.Join(); }
    }

    [Fact]
    public void A_briefly_held_file_is_read_after_all() => HeldBriefly(FileShare.None, () => Is(AppSettings.Load(), "Light", "Rose", @"X:\Frames"));

    [Theory]
    [InlineData(FileShare.None)]
    [InlineData(FileShare.Read)]
    public void A_change_is_saved_after_a_brief_hold(FileShare share)
    {
        var settings = AppSettings.Load();
        settings.Theme = "Dark";
        HeldBriefly(share, settings.Save);
        Is(AppSettings.Load(), "Dark", "Rose", @"X:\Frames");
    }

    [Fact]
    public void Defaults_never_replace_settings_that_could_not_be_read()
    {
        var settings = LoadWhileHeld();
        Is(settings, "Dark", "Butter", null);
        settings.ExportFolder = @"Y:\Other";
        settings.Save();
        Is(AppSettings.Load(), "Light", "Rose", @"Y:\Other"); // only what was changed since
        settings.Theme = "Dark";
        settings.Save();
        Is(AppSettings.Load(), "Dark", "Rose", @"Y:\Other"); // choosing what happens to be the default counts too
    }

    [Fact]
    public void A_file_that_stays_held_is_left_alone()
    {
        var before = File.ReadAllText(FilePath);
        var settings = LoadWhileHeld();
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None)) { settings.Accent = "Sky"; settings.Save(); }
        Assert.Equal(before, File.ReadAllText(FilePath));
        settings.Save(); // free again
        Is(AppSettings.Load(), "Light", "Sky", @"X:\Frames");
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("null")]
    public void A_damaged_file_opens_with_defaults_and_can_be_saved_again(string text)
    {
        File.WriteAllText(FilePath, text);
        var settings = AppSettings.Load();
        Is(settings, "Dark", "Butter", null);
        settings.Accent = "Sky";
        settings.Save();
        Is(AppSettings.Load(), "Dark", "Sky", null);
    }
}

namespace FrameGrabber.Tests;

/// <summary>No test may reach the user's own files or start the app. None of these opens a window or creates the App class.</summary>
public sealed class GuardTests
{
    [Fact]
    public void The_users_own_folders_are_recognized()
    {
        foreach (var folder in new[] { AppPaths.RealData, AppPaths.RealUpdates, AppPaths.RealPictures })
        {
            Assert.True(AppPaths.IsReal(folder));
            Assert.True(AppPaths.IsReal(folder.ToUpperInvariant() + "\\"));
            Assert.True(AppPaths.IsReal(Path.Combine(folder, "sub", "..", "settings.json")));
            Assert.False(AppPaths.IsReal(folder + "-other"));
        }
    }

    [Fact]
    public void This_test_run_uses_throwaway_folders()
    {
        Assert.True(App.Hosted);
        Assert.True(AppPaths.IsThrowaway);
        foreach (var path in new[] { AppPaths.Data, AppPaths.Updates, AppPaths.Exports, UpdateService.WorkDirectory, WindowPlacement.FilePath })
            Assert.False(AppPaths.IsReal(path));
    }

    [Fact]
    public void Only_FrameGrabber_itself_starts_up()
    {
        var app = typeof(App).Assembly;
        Assert.False(App.IsHosted(app));
        Assert.True(App.IsHosted(typeof(GuardTests).Assembly));
        Assert.True(App.IsHosted(null));
        // FrameGrabber.exe's entry point is in App, so the assembly it is compared with is the one that was started.
        Assert.Equal(typeof(App), app.EntryPoint!.DeclaringType);
    }
}

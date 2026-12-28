using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FrameGrabber.Tests;

[Collection("ui")]
public sealed class PreferencesTests(Ui ui)
{
    private const string Old = @"X:\Stills", New = @"X:\Other stills";

    /// <summary>A Preferences window whose settings are saved in the test run's folder.</summary>
    private sealed class Setup
    {
        public readonly AppSettings Settings = new() { ExportFolder = Old };
        public readonly PreferencesWindow Window;

        public Setup()
        {
            Settings.Save();
            Window = new PreferencesWindow(Settings, Old, chosen => { Settings.ExportFolder = chosen; Settings.Save(); });
        }

        public static string Saved() => File.ReadAllText(Path.Combine(AppPaths.Data, "settings.json"));

        public void ChangeEverything()
        {
            Ui.Named<RadioButton>(Window, "ThemeLight").IsChecked = true;
            Ui.Named<StackPanel>(Window, "TintPicks").Children.OfType<RadioButton>().Single(r => ((Theme.Tint)r.Tag).Name == "Sky").IsChecked = true;
            Window.ShowFolder(New);
        }

        public Button Button(string name) => Ui.Named<Button>(Window, name);
    }

    [Theory]
    [InlineData("cancel")]
    [InlineData("escape")]
    [InlineData("close")]
    public void Leaving_without_OK_puts_everything_back(string how) => ui.Run(() =>
    {
        var s = new Setup();
        var before = Setup.Saved();
        Ui.During(() => s.Window.ShowDialog(), w =>
        {
            Assert.False(s.Window.HasChanges);
            s.ChangeEverything();
            Assert.True(s.Window.HasChanges);
            Assert.Equal(("Light", "Sky"), (Theme.Mode, Theme.CurrentTint.Name)); // shown while choosing…
            Assert.Equal(before, Setup.Saved());                                  // …but not saved
            if (how == "escape") Ui.Press(w, Key.Escape);
            else Ui.Click(s.Button(how == "cancel" ? "CancelButton" : "CloseButton"));
        });
        Assert.NotEqual(true, s.Window.DialogResult);
        Assert.Equal(before, Setup.Saved());
        Assert.Equal(("Dark", "Butter", Old), (s.Settings.Theme, s.Settings.Accent, s.Settings.ExportFolder));
        Assert.Equal(("Dark", "Butter", true), (Theme.Mode, Theme.CurrentTint.Name, Theme.IsDark));
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OK_saves_every_setting(bool withEnter) => ui.Run(() =>
    {
        var s = new Setup();
        Ui.During(() => s.Window.ShowDialog(), w =>
        {
            s.ChangeEverything();
            if (withEnter) Ui.Press(w, Key.Enter);
            else Ui.Click(s.Button("OkButton"));
            Assert.False(w.IsVisible);
        });
        var saved = JsonSerializer.Deserialize<AppSettings>(Setup.Saved())!;
        Assert.Equal(("Light", "Sky", New), (saved.Theme, saved.Accent, saved.ExportFolder));
        Assert.Equal(("Light", "Sky"), (Theme.Mode, Theme.CurrentTint.Name));
        Assert.Equal(("Light", "Sky", New), (AppSettings.Load().Theme, AppSettings.Load().Accent, AppSettings.Load().ExportFolder));
    });

    [Fact]
    public void Pages_are_tabs_down_the_left_side_with_Cancel_then_OK() => ui.Run(() =>
    {
        var s = new Setup();
        Ui.During(() => s.Window.ShowDialog(), w =>
        {
            Assert.Equal("Preferences", w.Title);
            var items = Ui.Named<TabControl>(s.Window, "Tabs").Items.OfType<TabItem>().ToList();
            Assert.Equal(["Appearance", "Export"], items.Select(i => (string)i.Header));
            Assert.All(items, i => Assert.Equal((180.0, 32.0), (Math.Round(i.ActualWidth), Math.Round(i.ActualHeight))));
            Assert.True(items[0].IsKeyboardFocused);
            Ui.Press(w, Key.Down);
            Assert.True(items[1].IsSelected);

            Button cancel = s.Button("CancelButton"), ok = s.Button("OkButton");
            Point At(UIElement e) => e.TranslatePoint(default, w);
            Assert.Equal(8, At(ok).X - At(cancel).X - cancel.ActualWidth, 1.0);
            Assert.True(ok.IsDefault && cancel.IsCancel);
            Assert.InRange(w.ActualWidth - At(ok).X - ok.ActualWidth, 20, 24);
        });
    });

    [Fact]
    public void Every_page_fits_at_the_smallest_size() => ui.Run(() =>
    {
        var s = new Setup();
        Ui.During(() => s.Window.ShowDialog(), w =>
        {
            s.Window.ShowFolder(@"X:\" + string.Join('\\', Enumerable.Repeat("A long folder name", 9)));
            (w.Width, w.Height) = (w.MinWidth, w.MinHeight);
            foreach (TabItem item in Ui.Named<TabControl>(s.Window, "Tabs").Items)
            {
                item.IsSelected = true;
                Ui.Settle();
                var page = (ScrollViewer)item.Content;
                foreach (var control in Ui.All<Control>(page).Where(c => c.IsVisible && c is Button or RadioButton))
                    Assert.True(control.TranslatePoint(new Point(control.ActualWidth, 0), page).X <= page.ViewportWidth + 0.5, $"{item.Header}: {control} is cut off");
            }
        });
    });

    /// <summary>FrameGrabber closing by itself, for an update that finished downloading, while Preferences has unsaved changes.</summary>
    [Theory]
    [InlineData("Save", true, New)]
    [InlineData("Don't save", true, Old)]
    [InlineData("Cancel", false, Old)]
    public void Closing_the_app_asks_about_unsaved_changes(string answer, bool closes, string folder) => ui.Run(() =>
    {
        var s = new Setup();
        Ui.During(() => s.Window.ShowDialog(), w =>
        {
            s.ChangeEverything();
            var finished = false;
            Ui.During(() => finished = s.Window.TryFinish(), ask => Ui.Click(Ui.All<Button>(ask).Single(b => (string)b.Content == answer)));
            Assert.Equal((closes, !closes), (finished, w.IsVisible));
        });
        Assert.Equal(folder, s.Settings.ExportFolder);
        Assert.Equal(answer == "Save" ? "Sky" : "Butter", Theme.CurrentTint.Name);
    });
}

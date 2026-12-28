using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace FrameGrabber;

/// <summary>
/// Edit › Preferences: the theme and accent, and the export folder. OK saves every change; Cancel, Esc and the close button save
/// none, and put back the theme and accent, which show in the whole app while they are being chosen.
/// </summary>
public partial class PreferencesWindow : Window
{
    private readonly AppSettings settings;
    private readonly Action<string> setExportFolder;

    // As they were when the window opened: what Cancel goes back to, and what OK compares with.
    private readonly string oldMode = Theme.Mode, oldTint = Theme.CurrentTint.Name, oldFolder;
    private string mode = Theme.Mode, tint = Theme.CurrentTint.Name, folder;
    private bool saved;
    private readonly bool ready;

    /// <param name="exportFolder">The export folder in use, which is the default one until the user has chosen another.</param>
    /// <param name="setExportFolder">Starts using another export folder and remembers it.</param>
    public PreferencesWindow(AppSettings settings, string exportFolder, Action<string> setExportFolder)
    {
        this.settings = settings;
        this.setExportFolder = setExportFolder;
        oldFolder = folder = exportFolder;
        InitializeComponent();
        WindowFrame.Attach(this, Root, null, MaximizeButton, CloseButton, 50);
        WindowPlacement.Track(this, "Preferences");

        (mode switch { "System" => ThemeSystem, "Light" => ThemeLight, _ => ThemeDark }).IsChecked = true;
        foreach (var choice in Theme.Tints)
        {
            var pick = new RadioButton { GroupName = "Accent", Tag = choice, ToolTip = choice.Name, Style = (Style)FindResource("SwatchOption"), IsChecked = choice.Name == tint };
            AutomationProperties.SetName(pick, choice.Name);
            pick.Checked += (_, _) => { tint = choice.Name; Preview(); };
            TintPicks.Children.Add(pick);
        }
        ShowTints();
        FolderText.Text = folder;
        ready = true;

        Theme.Changed += ShowTints;
        Loaded += (_, _) => (Tabs.SelectedItem as TabItem)?.Focus();
        Closed += (_, _) =>
        {
            Theme.Changed -= ShowTints;
            if (!saved && (Theme.Mode != oldMode || Theme.CurrentTint.Name != oldTint)) Theme.Apply(oldMode, oldTint);
        };
    }

    public bool HasChanges => !saved && (mode != oldMode || tint != oldTint || folder != oldFolder);

    /// <summary>
    /// Closes the window because FrameGrabber is about to close, after asking what to do with changes that aren't saved yet.
    /// False means stay: the user chose Cancel.
    /// </summary>
    public bool TryFinish()
    {
        if (HasChanges)
        {
            var answer = Dialogs.Choose(this, "Save your Preferences changes?", "FrameGrabber is about to close, and Preferences has changes that aren't saved yet.", "Save", "Don't save");
            if (answer < 0) return false;
            if (answer == 0) Save();
        }
        Close();
        return true;
    }

    private void Ok_Click(object s, RoutedEventArgs e)
    {
        Save();
        DialogResult = true;
    }

    private void Save()
    {
        if (mode != oldMode || tint != oldTint)
        {
            settings.Theme = mode;
            settings.Accent = tint;
            settings.Save();
        }
        if (folder != oldFolder) setExportFolder(folder);
        saved = true;
    }

    private void Theme_Checked(object s, RoutedEventArgs e)
    {
        if (!ready) return;
        mode = (string)((FrameworkElement)s).Tag;
        Preview();
    }

    /// <summary>Shows the theme and accent picked in the whole app; nothing is saved until OK.</summary>
    private void Preview() => Theme.Apply(mode, tint);

    /// <summary>Each swatch shows its accent as the current theme draws it, and the chosen one's name stands beside them.</summary>
    private void ShowTints()
    {
        TintName.Text = tint;
        foreach (var pick in TintPicks.Children.OfType<RadioButton>())
            if (pick.Tag is Theme.Tint choice) pick.Background = new SolidColorBrush(Theme.IsDark ? choice.Dark : choice.LightFill);
    }

    private void ChangeFolder_Click(object s, RoutedEventArgs e)
    {
        if (MainWindow.AskExportFolder(this, folder) is { } chosen) ShowFolder(chosen);
    }

    /// <summary>Shows a folder that was just chosen; OK starts using it.</summary>
    public void ShowFolder(string chosen) => FolderText.Text = folder = chosen;
}

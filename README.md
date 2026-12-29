<p align="center">
  <img src="assets/FrameGrabber-icon.png" width="96" alt="FrameGrabber icon">
</p>

<h1 align="center">FrameGrabber</h1>

<p align="center">
  <strong>The exact frame you want, as a full-resolution PNG, in seconds.</strong><br>
  A free, open-source Windows app for pulling clean stills out of any video, with no editing suite needed.
</p>

<p align="center">
  <a href="https://github.com/dgoldwas/FrameGrabber/releases/latest"><strong>⬇ Download for Windows</strong></a>
  &nbsp;·&nbsp;
  <a href="#full-feature-list">Features</a>
  &nbsp;·&nbsp;
  <a href="docs/HELP.md">Help</a>
  &nbsp;·&nbsp;
  <a href="#version-log">What's new</a>
</p>

![FrameGrabber on a battle scene from Tears of Steel, with a frame queue of eight stills, each marked on the timeline](docs/screenshots/hero.png)

Screenshots of a paused player are soft, scaled to your monitor and stuck with whatever overlay the player draws. Opening an editor just to export one frame takes minutes. FrameGrabber does one job: drop in a video, land on the exact frame, and save a native-resolution PNG named after its timecode.

It's made for editors pulling reference frames, creators making thumbnails, archivists cataloging footage, and anyone who has paused a video and wished the screenshot looked as good as the film.

## Why FrameGrabber

**🎯 Frame-accurate, not "close enough".** Step one source frame at a time, jump by 1 or 5 seconds, skip between chapters, or type a timecode such as `00:01:23.11`. What you see in the preview is exactly the frame you get.

**🖼 Full-resolution output.** Every PNG is rendered by FFmpeg at the video's native resolution: 1080p, 4K or more. It isn't a screen capture, so nothing is scaled down and no player controls get in the way.

**📋 Grab a whole shot list at once.** Queue as many frames as you like. Each one gets a thumbnail, its chapter and a mark on the timeline. Export them all with one click, or save the queue and pick up later.

**🌈 HDR that doesn't look washed out.** HDR10, HLG and Dolby Vision footage is detected and tone-mapped to SDR, so stills from HDR sources look right on any screen and in any document.

**⌨️ Built for speed.** Nearly every action has a keyboard shortcut. Arrow keys step frames, Ctrl+Enter queues, Ctrl+E exports, and Ctrl+C copies the full-resolution frame straight to the clipboard to paste into Slack, Docs or Photoshop.

**✨ Looks at home on Windows 11.** A glass interface in light or dark, with seven accent colors. The window even takes a subtle tint from the frame you're on.

![FrameGrabber on a canal scene from Tears of Steel, previewing a queued frame](docs/screenshots/canal.png)

<table>
  <tr>
    <td width="50%"><img src="docs/screenshots/settings.png" alt="Preferences: theme, seven accents, and export folder"></td>
    <td width="50%"><img src="docs/screenshots/shortcuts.png" alt="The keyboard shortcuts sheet"></td>
  </tr>
  <tr>
    <td align="center"><sub>Pick a theme, an accent and a default export folder</sub></td>
    <td align="center"><sub>Nearly every command has a shortcut; Help › Keyboard shortcuts lists them</sub></td>
  </tr>
</table>

**🧰 Plays almost anything.** MKV, MP4, MOV, WebM, AVI, M4V and transport streams: if FFmpeg can read it, FrameGrabber can grab from it. The installer brings FFmpeg along, so there is nothing else to set up.

**🔄 Stays up to date.** FrameGrabber checks for new releases, and downloads and installs them when you say so.

## Get started in a minute

1. **[Download the installer](https://github.com/dgoldwas/FrameGrabber/releases/latest)** (`FrameGrabber-<version>-Setup.exe`) and run it.
2. Open FrameGrabber. Setup has already put FFmpeg in place, and the Microsoft .NET 8 Desktop Runtime too if your PC didn't have it.
3. Drag a video onto the window, find your frame, and press **Export PNG**.

Free and open source under the [MIT License](LICENSE). Windows 10 or later. See [Requirements](#requirements) for details.

<sub>Demo footage: <a href="https://mango.blender.org/">Tears of Steel</a>, © Blender Foundation, <a href="https://creativecommons.org/licenses/by/3.0/">CC BY 3.0</a>. Shown with chapter markers added.</sub>

---

## Full feature list

- Drag and drop video files directly onto the app.
- Browse for files when drag and drop is not convenient.
- Supports common FFmpeg-readable containers, including MKV, MP4, MOV, WebM, AVI, M4V, and transport streams.
- Scrub through the video with a timeline.
- Step forward or backward one source frame at a time.
- Jump between embedded video chapters when chapter metadata is available.
- Enter an exact frame timecode in `HH:MM:SS.frames` format, or enter seconds such as `93.5`.
- Automatically render a preview for the selected moment.
- Export a PNG at the source video's native resolution.
- Use a stable, recreation-friendly filename such as `scene-00-01-23.11.png`.
- Detect and display source resolution, codec, pixel format, color depth, color space, transfer, and primaries.
- Detect HDR10/PQ, HLG, wide-gamut BT.2020, and Dolby Vision metadata when FFprobe exposes it.
- Tone-map HDR and Dolby Vision frames to SDR BT.709 for both the preview and exported PNG.
- Choose a default export folder. The choice persists between launches.
- Build a queue of frames, edit queued timecodes, preview queue items, remove items, and batch-export them. The queue is always in timecode order. Queued frames show a thumbnail and their chapter, and appear as marks on the timeline.
- Undo and redo changes to the queue (Ctrl+Z, Ctrl+Y).
- Copy the current frame at full resolution (Ctrl+C) or its timecode (Ctrl+Shift+C) to the clipboard.
- Save queues as JSON and open them later to restore the source video and exact frame list. Opening a queue renders the thumbnails of its frames in the background.
- File › New (Ctrl+N) and File › Close project (Ctrl+W) return to an empty window. Closing a changed queue, whether by New, Close project, opening another queue, installing an update or closing FrameGrabber, first asks whether to save it.
- A two-row top bar, as in WB Tunes and Spreadshot: the name, the open video, a gear for Preferences and the window buttons, with the menus (File, Edit, Navigate, Help) below. The menus hold every command and its shortcut. Help › Keyboard shortcuts lists the main ones.
- Help inside the app: Help › FrameGrabber Help (F1) opens a searchable guide with frequently asked questions, which works offline. It is the same text as [docs/HELP.md](docs/HELP.md). The Help menu also opens a new GitHub issue to report a problem, with the FrameGrabber version, Windows version and processor type filled in.
- Glass interface in light and dark themes with a choice of seven accents (Butter, Graphite, Sky, Mint, Rose, Violet, Coral), the same ones as RadioStudio and VideoTrimmer. Pick them in Edit › Preferences (Ctrl+, or the gear), where the whole window shows each choice right away; OK keeps your changes and Cancel puts back what you had. System follows Windows' app mode. The window takes a faint tint from the current frame.
- Every window opens again where you left it, with the same size and on the same monitor, and maximized if it was. If that monitor is gone, the window moves to one that is there.
- Short news, such as a finished export, shows for a few seconds at the bottom right. Problems stay there until you close them.
- Open a video by passing its path on the command line, for example from Open with.
- Custom multi-resolution Windows application icon, "Lifted Frame": one still lifted out of a stack of frames. The artwork is `assets/FrameGrabber-icon.svg`; `assets/make-icon.ps1` rebuilds the `.ico` from its 1024 px PNG.

## Requirements

- Windows 10 or later.
- For the installer: nothing else. Setup installs FFmpeg into the folder shared by Warm Butter apps, and installs the Microsoft .NET 8 Desktop Runtime (x64) if it is missing, which needs an internet connection.
- For a normal source build: .NET 8 Desktop Runtime and FFmpeg/FFprobe beside the app or on `PATH`.
- For the single-file portable build: FFmpeg/FFprobe beside the app or on `PATH`; .NET is included.
- For a locally built, FFmpeg-bundled executable: no separate .NET or FFmpeg installation.

FrameGrabber uses the `ffmpeg` and `ffprobe` command-line tools rather than embedding a media library. This keeps the application small and lets FFmpeg provide broad codec and container support.

FrameGrabber looks for `ffmpeg.exe` and `ffprobe.exe` in this order:

1. The FFmpeg shared by installed Warm Butter apps, `C:\Program Files\WarmButter\_Common\FFmpeg\9.0.2-btbn-2026-10-27`. The installer puts it there.
2. The copies embedded in a locally built FFmpeg-bundled executable. On first run, it extracts them to `%LOCALAPPDATA%\FrameGrabber\tools` so Windows can launch them. .NET may also extract runtime files to `%TEMP%\.net`.
3. Beside `FrameGrabber.exe`, then on `PATH`.

## FFmpeg

The installer includes FFmpeg 9.0.2 from the BtbN FFmpeg-Builds release `autobuild-2026-10-27-18-38` (the win64 GPL shared build: `ffmpeg.exe`, `ffprobe.exe` and their DLLs). BtbN no longer offers that release, so the build downloads [our unchanged copy, published with its source code](https://github.com/dgoldwas/ffmpeg-builds/releases/tag/ffmpeg-n9.0.2-36-g6882969ce9-win64-gpl-shared-9.0). It goes into `C:\Program Files\WarmButter\_Common\FFmpeg\9.0.2-btbn-2026-10-27`, which other Warm Butter apps that use the same build share instead of installing their own copy. Windows counts the apps that use it, and uninstalling the last of them removes it. The folder also holds `FFmpeg-LICENSE.txt` and `FFmpeg-BUILD.txt`, which name the exact archive and its SHA-256.

For a portable copy, install an FFmpeg Windows build that includes both `ffmpeg.exe` and `ffprobe.exe`, then add their `bin` directory to your system or user `PATH`, or place the files beside `FrameGrabber.exe`.

Verify the installation from PowerShell:

```powershell
ffmpeg -version
ffprobe -version
```

If either command is not recognized and the tools are not beside FrameGrabber, restart FrameGrabber after updating `PATH`.

On startup, FrameGrabber checks for both tools. If either is missing (for example in a portable copy on a PC without FFmpeg), it offers to install the Gyan FFmpeg Essentials package (`Gyan.FFmpeg.Essentials`) automatically with `winget`. The installation requires Windows Package Manager to be available and may require restarting FrameGrabber before the refreshed `PATH` is visible.

## Running from source

Clone the repository, open a PowerShell window in the repository folder, and run:

```powershell
dotnet restore src
dotnet run --project src
```

To try a build without touching the settings of the installed copy, set `FRAMEGRABBER_DATA` to an empty folder first. FrameGrabber then keeps its settings, window positions, downloads and default export folder there, and doesn't check for updates by itself:

```powershell
$env:FRAMEGRABBER_DATA = "$env:TEMP\framegrabber-try"
dotnet run --project src
```

To run the tests, which need FFmpeg (as the app does), open FrameGrabber's windows on the desktop for a few seconds, and use a throwaway folder of their own:

```powershell
dotnet test tests\FrameGrabber.Tests
```

To create a Release build:

```powershell
dotnet publish src -c Release --no-restore
```

The published executable is written to:

```text
src\bin\Release\net8.0-windows\publish\FrameGrabber.exe
```

## Installer

To build the Windows installer, run:

```powershell
.\scripts\build-installer.ps1
```

This needs the .NET 8 SDK and [Inno Setup 6](https://jrsoftware.org/isinfo.php), and writes `artifacts\FrameGrabber-<version>-Setup.exe`. The installer puts FrameGrabber in `C:\Program Files\WarmButter\FrameGrabber`, adds a Start Menu shortcut in a `WarmButter` folder (and an optional desktop shortcut), and requires administrator permission. `FrameGrabber.exe` there is a framework-dependent single-file build: it runs on the Microsoft .NET 8 Desktop Runtime in `C:\Program Files\dotnet`, shared with other .NET apps. If no 8.x Desktop Runtime is present, Setup downloads Microsoft's installer from `https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe` and runs it before installing FrameGrabber (also in `/SILENT` mode, which updates use); if that fails, Setup stops and points to https://dotnet.microsoft.com/download/dotnet/8.0. Setup also installs the shared FFmpeg described under [FFmpeg](#ffmpeg). The script verifies the FFmpeg archive's SHA-256; it reuses the copy in `artifacts\.cache` and downloads it only when that is missing. A copy installed by an earlier release in `C:\Program Files\FrameGrabber` is removed when you install over it. Your settings in `%LOCALAPPDATA%\FrameGrabber` are left in place, including after an uninstall.

- `-Install` installs the new build after compiling it.
- `-Release` publishes the installer as GitHub release `v<version>`. Commit first, so the tag matches the build.

**Help › Check for Updates…** looks for the latest GitHub release and shows the result in a window, the same one in every Warm Butter app: up to date, a new version, or why the check failed. FrameGrabber also checks shortly after it starts and every six hours; those checks open nothing. When a newer release exists, a dot appears on **Help** and the item becomes **Update to …**. **Download and install** fetches the installer and checks its SHA-256 while you keep working; the Help item shows how far it is, and choosing it lets you cancel. When it is ready, FrameGrabber asks before it closes, installs through a Windows permission prompt, and reopens. If you choose Later, the Help item becomes **Restart to update…** until you close FrameGrabber. The queue is not kept across an update; FrameGrabber offers to save a changed one first. Updates always install to the Program Files location, even if you run the check from a portable copy.

## Single-file portable build

For an installer-free copy, build a single executable without third-party media binaries by running:

```powershell
.\scripts\publish-release.ps1
```

This writes `dist\release\FrameGrabber.exe`. It runs without an installed .NET runtime. Put `ffmpeg.exe` and `ffprobe.exe` beside it after obtaining those tools from their distributor, or let FrameGrabber offer to install them through `winget`.

To build a fully self-contained executable for your own use, on a Windows build machine with .NET 8 SDK, FFmpeg, and FFprobe installed, run:

```powershell
.\scripts\publish-portable.ps1
```

The script writes `personal-release\FrameGrabber-v<version>-personal.exe`. The script uses the FFmpeg executables on `PATH`; pass `-FfmpegExe` and `-FfprobeExe` to select other builds. It embeds those binaries at publish time, and Git ignores the resulting executable. The resulting executable is for Windows x64 and is substantially larger than the normal build.

The installed Gyan Essentials build tested for this project identifies itself as GPLv3, statically links many libraries, and uses `--enable-gpl`. The locally bundled executable is for personal use only unless you have resolved FrameGrabber's licensing and the corresponding-source obligations for the exact FFmpeg build. It is not a release artifact. The public release (the installer) installs the unmodified BtbN GPL build described under [FFmpeg](#ffmpeg) as separate programs beside FrameGrabber, with its license and a note naming the exact source build. See [FFmpeg's legal guidance](https://ffmpeg.org/legal.html) and [GNU's GPL FAQ](https://www.gnu.org/licenses/gpl-faq.en.html).

## Using FrameGrabber

The full guide is in [docs/HELP.md](docs/HELP.md), and in the app under **Help › FrameGrabber Help** (F1). In short:

1. Drop a video onto the window, or select **Browse files**.
2. Move the timeline, use the buttons under it or the arrow keys, or type a timecode in **Jump to** and press **Enter**.
3. Check the preview image. HDR and Dolby Vision sources are labeled and shown through the SDR tone-map.
4. Choose an export folder with **Change** if needed.
5. Select **Export PNG**, or select **Queue** for each frame you want and then **Export all**.

Queued frames are always in timecode order. Each one can be edited, shown or removed. **File › Save queue** writes a JSON file with the location of the video and the timecodes; **File › Open queue…** restores it.

Exports are saved as:

```text
original-filename-HH-MM-SS.frames.png
```

Colons are replaced with hyphens so the filename is valid on Windows and remains easy to map back to the original timecode. A file that already has that name is replaced.

## HDR and Dolby Vision handling

FrameGrabber reads stream metadata through FFprobe. When a source is identified as HDR or Dolby Vision, the frame is converted through an FFmpeg linear-light tone-map and output in SDR BT.709 RGB PNG format. This means the exported PNG is suitable for normal SDR applications and displays.

HDR metadata detection depends on what is present in the source stream. A file with missing or stripped metadata may be reported as SDR even if its origin was HDR.

Regular SDR sources are exported without tone-mapping. A 10-bit SDR source remains treated as SDR when its transfer and primaries indicate SDR.

## Project structure

```text
src\                      The app (WPF, .NET 8)
  FrameGrabber.csproj     Project definition; <Version> lives here
  App.xaml.cs             Startup
  AppPaths.cs             Where FrameGrabber keeps its files
  BusyFile.cs             Tries again when another program holds one of them
  Styles.xaml             Control styles, shared with the other Warm Butter apps
  Theme.cs                Light and dark colors, and the accents
  MainWindow.xaml         Main application layout
  MainWindow.xaml.cs      UI events and application workflow
  MainWindow.Menu.cs      Menu bar, commands and the queue file
  MainWindow.Look.cs      Backdrop tint, timeline marks and the open video's name
  MainWindow.News.cs      Status bar text and news
  MainWindow.Updates.cs   Help menu update item and flow
  MainWindow.Help.cs      The rest of the Help menu, and About
  HelpWindow.xaml         FrameGrabber Help (F1)
  HelpContent.cs          Its topics, from docs\HELP.md, and the web links
  MarkdownDocument.cs     Draws the topics
  UpdateWindow.cs         The update window and what it says
  PreferencesWindow.xaml  Preferences (Ctrl+,)
  ShortcutsWindow.xaml    Keyboard shortcuts sheet
  Dialogs.cs              Questions and messages
  Toasts.cs               News at the bottom right, clear of the export buttons
  TransportRow.cs         Wraps the buttons under the timeline
  WindowPlacement.cs      Remembers where each window was
  MediaService.cs         FFprobe metadata and FFmpeg frame extraction
  MediaTools.cs           Finds the FFmpeg tools
  Models.cs               Video metadata and queue models
  UpdateService.cs        GitHub release check and update installer launch
tests\                    Tests
assets\                   Icon artwork; make-icon.ps1 rebuilds the .ico
installer\                Inno Setup script
scripts\                  build-installer.ps1, publish-release.ps1, publish-portable.ps1, version-format.ps1, prune-installers.ps1
docs\HELP.md              The help guide, built into the app
docs\screenshots\         README screenshots
```

## Versioning and releases

FrameGrabber uses date-based release versions in the format `YYYY.MM.DD.#`, where `#` is the release count for that day, starting at 1 without zero padding: `2026.12.29.1`, then `2026.12.29.2`, up to `2026.12.29.10` and beyond. Releases up to 2026.12.28 left the number off the first release of a day; they keep their names. The version is set in one place, `<Version>` in `src\FrameGrabber.csproj`; `build-installer.ps1 -Release` tags `v<Version>`, and the update check compares against it. The build scripts refuse a new version with a missing or padded number, and `-Release` also refuses one that isn't the next for its day (`scripts\version-format.ps1`, checked by `tests\version-format.ps1`).

## Version log

### v2026.12.29.2

- FrameGrabber no longer forgets where its windows were, or your theme, accent and export folder, when another program briefly holds the file they are kept in. It tries again for a moment, and if the file stays busy it leaves what is in it alone.

### v2026.12.29.1

- Help opens inside the app with F1: a guide and answers to common questions, which you can search and read without the internet.
- The Help menu also has Report a problem, What's new, and links to GitHub and the Warm Butter Design website. The shortcuts list is still there, as Help › Keyboard shortcuts, but no longer opens with F1.
- Exporting at the very end of a video, where there is no picture, no longer says that a file was saved. FrameGrabber says there is no picture there, and Export all still saves the others.

### v2026.12.28.2

- Check for updates shows its result in a window, the same as in the other Warm Butter apps, instead of a message at the bottom right. A slow check can be canceled.
- An update downloads while you keep working, can be canceled from the Help menu, and asks before FrameGrabber closes to install it.

### v2026.12.28.1

- The main window has the same top bar as WB Tunes and Spreadshot. The first row shows FrameGrabber's name, the open video and its details, a gear for Preferences and the window buttons; the menus have a row of their own below.
- The Start Menu shortcut is now in a WarmButter folder, shared with other Warm Butter apps. Installing over an earlier release removes the old shortcut.

### v2026.12.28

- Settings is now called Preferences. It has tabs down the left side, and OK and Cancel: changes are saved with OK, and Cancel puts everything back.
- Buttons, fields, dropdowns, the timeline and panels have the same sizes and shapes as WB Tunes and the other Warm Butter apps.
- Questions appear in FrameGrabber's own style instead of plain Windows message boxes. News and problems appear at the bottom right.
- FrameGrabber remembers where each window was, its size and whether it was maximized.
- A timecode that can't be read is explained under its field.
- The bottom corners of the main panels are no longer cut off.
- In a narrow window the step and chapter buttons are no longer cut off: the jump, queue and export buttons move to a line of their own.

### v2026.12.02

- The installer now includes FFmpeg 9.0.2 (BtbN GPL shared build). It goes into `C:\Program Files\WarmButter\_Common\FFmpeg\9.0.2-btbn-2026-10-27`, shared with other Warm Butter apps, and FrameGrabber looks there first. No more `winget` step after installing.
- The installed `FrameGrabber.exe` now uses the shared Microsoft .NET 8 Desktop Runtime instead of carrying its own, so it is much smaller. Setup installs the runtime first if it is missing. Portable builds are still self-contained.
- Installing over an earlier release removes any `ffmpeg.exe` or `ffprobe.exe` placed beside `FrameGrabber.exe` in Program Files.

### v2026.11.16.1

- New app icon, "Lifted Frame": one still lifted out of a stack of frames. The title bar shows the same mark in the accent color.
- File › New (Ctrl+N) and File › Close project (Ctrl+W) return to an empty window.
- A changed frame queue is no longer lost without warning: New, Close project, opening another queue, installing an update and closing FrameGrabber first offer to save it.
- Opening a saved queue renders the thumbnails of its frames.

### v2026.11.16

- New glass interface with the menu bar merged into the title bar, as in VideoTrimmer: File, Edit, Navigate and Help hold every command with its shortcut, and Help › Keyboard shortcuts (F1) lists them.
- Light and dark themes with seven accents, chosen in Edit › Settings (Ctrl+,); System follows Windows. Settings also holds the export folder.
- The window takes a faint tint from the current frame; the timeline marks chapter starts and queued frames.
- Queued frames show a thumbnail and their chapter. Queue changes can be undone and redone (Ctrl+Z, Ctrl+Y).
- Copy the current frame (Ctrl+C) or its timecode (Ctrl+Shift+C); go to a timecode with Ctrl+G; step chapters with Page Up and Page Down.
- Check for updates moved to the Help menu, which shows a dot when an update is waiting.

### v2026.11.09.1

- The installer now installs to `C:\Program Files\WarmButter\FrameGrabber` and removes the earlier `Program Files\FrameGrabber` copy.

### v2026.11.09

- Added a Windows installer (`build-installer.ps1`) that installs to Program Files without bundling FFmpeg.
- Added **Check for updates**, which finds the latest GitHub release and installs it.

### v2026.10.20

- Refined the main window so the preview, transport, video details, and queue stay usable on a narrower window. Below about 980 pixels, the side panel stacks under the preview.
- Added keyboard transport: Left and Right step one frame, Shift steps one second, Ctrl steps five seconds, Ctrl+O opens a video, Ctrl+E exports the current frame, and Ctrl+Enter adds it to the queue.
- Restored the chapter bar. Videos with chapter metadata show the chapter title, and Previous and Next step between chapters.
- Fixed frame timecodes so the clock, Show, and queue export all use the same `HH:MM:SS.frames` frame. On 23.976, 29.97, and 59.94 footage, the frame field is counted at the rounded rate instead of being added as a fraction of a real second.
- Seek previews and exports with a microsecond timestamp so FFmpeg returns the requested frame.

### v2026.09.23

- Added support for FFmpeg and FFprobe placed beside FrameGrabber, allowing an installer-free setup without changing `PATH`.
- Added self-contained single-file publishing and an optional local build that embeds FFmpeg tools.
- Documented FFmpeg redistribution requirements; public release assets do not include FFmpeg binaries.

### v2026.09.12.1

- Added frame-forward and frame-backward navigation.
- Added one-second and five-second seek controls.
- Added chapter navigation and automatic chapter-selector synchronization.
- Added editable frame queues with preview, remove, reorder, import, export, clear, and batch PNG export actions.
- Added direct timeline click seeking.
- Added a custom Windows application icon and refined dark ComboBox styling.
- Added a persistent default export folder.

### v2026.09.12

- Initial FrameGrabber release.
- Added drag-and-drop video loading, FFmpeg metadata inspection, frame preview, HDR/Dolby Vision SDR tone-mapping, native-resolution PNG export, and timecode-based filenames.

## License

FrameGrabber is released under the [MIT License](LICENSE). FFmpeg is not part of FrameGrabber and is covered by its own license; the build the installer includes is GPL (see `FFmpeg-LICENSE.txt` beside it).

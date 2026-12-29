# FrameGrabber Help

FrameGrabber saves exact frames of a video as full-resolution PNG pictures. This guide is also in the app: choose **Help › FrameGrabber Help** or press F1.

# Start here

## Getting started

FrameGrabber saves single frames of a video as PNG pictures, at the video's full resolution.

1. Open FrameGrabber. After installing, it is in the Start menu, in the **WarmButter** folder.
2. Drag a video onto the window, or select **Browse files** and choose one.
3. Find the frame you want. Drag the timeline to get close, then use **Frame** and the arrow keys to move one frame at a time.
4. Select **Export PNG**, or press Ctrl+E.

The picture goes into your Pictures folder until you choose another one. Its name is the video's name and the frame's timecode, such as `holiday-00-01-23.11.png`.

To save several frames, add each one to the queue with **Queue** or Ctrl+Enter, then select **Export all**. See [The frame queue](#the-frame-queue).

FrameGrabber only reads your video. It never changes it.

## The main window

- **Title bar.** The name of the open video and its details, a gear that opens Preferences, and the window buttons.
- **Menus.** File, Edit, Navigate and Help hold every command and show its shortcut, if it has one.
- **Preview.** The frame you are on, with its timecode in the corner.
- **Timeline and buttons.** Under the preview: the timeline, the step buttons, the chapter controls if the video has chapters, **Jump to**, **Queue** and **Export PNG**.
- **Video.** The video's name and location, its resolution, format, color depth and frame rate, and the folder your pictures are saved in.
- **Frame queue.** The frames you have collected.
- **Status bar.** What FrameGrabber is doing now.

Short messages, such as a finished export, appear at the bottom right and leave by themselves. Messages about a problem stay until you close them.

In a narrow window, **Video** and **Frame queue** move below the preview, and you scroll down to them. FrameGrabber opens again where you left it, with the same size.

## Keyboard shortcuts

**Help › Keyboard shortcuts** shows the main ones in a small window.

### Moving around

| Do this | Press |
|---|---|
| Previous or next frame | Left / Right |
| Back or forward 1 second | Shift+Left / Shift+Right |
| Back or forward 5 seconds | Ctrl+Left / Ctrl+Right |
| Previous or next chapter | Page Up / Page Down |
| Go to a timecode | Ctrl+G |

### Frames and the queue

| Do this | Press |
|---|---|
| Export this frame as a PNG | Ctrl+E |
| Add this frame to the queue | Ctrl+Enter |
| Remove the selected frame from the queue | Del |
| Export every queued frame | Ctrl+Shift+E |
| Copy this frame | Ctrl+C |
| Copy this frame's timecode | Ctrl+Shift+C |
| Undo a change to the queue | Ctrl+Z |
| Redo a change to the queue | Ctrl+Y or Ctrl+Shift+Z |

### Files, Preferences and help

| Do this | Press |
|---|---|
| New | Ctrl+N |
| Close project | Ctrl+W |
| Open a video | Ctrl+O |
| Open a queue | Ctrl+Shift+O |
| Save the queue | Ctrl+S |
| Save the queue under another name | Ctrl+Shift+S |
| Preferences | Ctrl+, |
| FrameGrabber Help | F1 |
| Exit | Alt+F4 |

While you type in a box, keys such as the arrows, Del and Ctrl+C work on the text. If a shortcut seems to do nothing, click the timeline and try again.

# Questions

## Videos and pictures

### Which videos can I open?

Most of them: MKV, MP4, MOV, WebM, AVI, M4V and TS files, and others that FFmpeg can read. FFmpeg is the free tool FrameGrabber uses to read video. If the **Open video** window doesn't list your file, change **Video files** to **All files**, or drag the file onto FrameGrabber.

### Does FrameGrabber play videos?

No. It shows one frame at a time, without sound.

### Is the picture as good as the video?

Yes. FrameGrabber reads the frame again from the video and saves it at the video's own resolution. The preview is a smaller copy, so the saved picture is often sharper than what you see. HDR frames are converted to normal color; see [HDR and Dolby Vision](#hdr-and-dolby-vision).

### Can I save JPEG files?

No, only PNG. To use a frame somewhere else without a file, copy it with Ctrl+C and paste it into another app.

### Where did my picture go?

The folder is shown at the bottom of the **Video** panel. It is your Pictures folder unless you chose another one.

### What happens if the file is already there?

FrameGrabber replaces it without asking. The same frame of the same video always gets the same name. Two different videos with the same file name can also get the same picture names, so use a different export folder for each.

### Can I work on two videos at once?

Not in one window. Opening another video replaces the first one, and the queue stays.

## The queue

### Why did my frames change order?

The queue is always in timecode order, whatever order you add frames in.

### Does the queue come back when I restart FrameGrabber?

Only if you save it. Choose **File › Save queue**, and open it later with **File › Open queue…**. If you close FrameGrabber with a queue that isn't saved, it asks first.

### Can I undo removing a frame?

Yes. Press Ctrl+Z, or choose **Edit › Undo**. That also brings back a cleared queue.

## Updates and privacy

### Does FrameGrabber send my videos anywhere?

No. Videos, pictures and queues stay on your computer.

### Does it need the internet?

Not for your videos or for this help. FrameGrabber uses the internet to look for updates on GitHub and to download one when you ask for it. If FFmpeg is missing, it can also download that, after asking you.

### Is it free?

Yes. FrameGrabber is free and open source, under the MIT License.

### Where are my settings?

In `%LOCALAPPDATA%\FrameGrabber`. Paste that into the address bar of File Explorer to open the folder. Settings stay there if you uninstall FrameGrabber.

# Using FrameGrabber

## Opening a video

There are several ways to open a video:

- Drag it onto the FrameGrabber window. If you drop several files, only the first one opens.
- Select **Browse files** in the empty window.
- Choose **File › Open video…** or press Ctrl+O.
- In File Explorer, use **Open with** and choose FrameGrabber.

The **Video** panel then shows the video's resolution, format, color depth and frame rate.

Opening another video keeps the frames in the queue, and their timecodes then apply to the new video. To start with an empty queue, choose **File › New** first. **New** and **Close project** do the same thing: they close the video and empty the queue. If the queue has changes that aren't saved, FrameGrabber asks whether to save them.

## Finding a frame

### Timeline

Drag the round handle to move through the video. The timecode changes as you drag, and the preview follows when you let go. Click anywhere on the line to jump there.

Small lines on the timeline show where chapters start. Diamonds show the frames in your queue.

### Steps

The buttons under the timeline move by one frame, 1 second or 5 seconds. The arrow keys do the same: alone for one frame, with Shift for 1 second, and with Ctrl for 5 seconds.

### Chapters

If the video has chapters, a list of them appears beside the step buttons. Choose one to jump to its start, or use the arrows on each side, or Page Up and Page Down. Without chapters, these controls are hidden.

### Jump to a time

Press Ctrl+G or click in the **Jump to** box, type a [timecode](#timecodes) or a number of seconds, and press Enter or select **Go**.

## Timecodes

A timecode names one exact frame. It has the form `HH:MM:SS.frames`: hours, minutes, seconds, and then the frame within that second.

`00:01:23.11` means 1 minute, 23 seconds and 11 frames. The last part is not hundredths of a second. In a video with 24 frames per second it runs from 00 to 23.

- You can type a number of seconds instead, such as `93.5`.
- Type all three parts. `1:23` is read as 1 hour and 23 minutes, not 1 minute and 23 seconds.
- A time past the end goes to the end of the video.

Some videos have a frame rate such as 29.97 or 23.976. FrameGrabber counts those as 30 or 24 frames to a second, so in a long video the timecode is slightly behind the clock of a video player.

To use a timecode somewhere else, press Ctrl+Shift+C to copy it.

## Saving a frame

Select **Export PNG**, choose **File › Export this frame**, or press Ctrl+E. FrameGrabber saves the frame as a PNG picture at the video's full resolution, with nothing added to it.

The name is made of the video's name and the timecode, with hyphens in place of colons: `holiday-00-01-23.11.png`. If a file with that name is already in the folder, it is replaced.

### Choosing the folder

Pictures go into your Pictures folder until you choose another one. Select **Change** in the **Video** panel, choose **File › Choose export folder…**, or use the **Export** page in Preferences. FrameGrabber remembers the folder.

### Copying instead of saving

Press Ctrl+C, or choose **Edit › Copy frame**, to copy the frame at full resolution. Paste it into a document, a chat or a picture editor.

## The frame queue

The queue collects frames so you can save them all together.

### Adding frames

Find a frame and select **Queue**, or press Ctrl+Enter. Each frame appears once, with a small picture, its timecode and its chapter. The queue is always in timecode order.

### Changing the queue

- Select the eye to show a frame in the preview.
- Select the cross to remove a frame, or select its row and press Del.
- To change a frame, edit its timecode in the list and press Enter to see it.
- **Clear** removes every frame.
- Ctrl+Z undoes a change to the queue, and Ctrl+Y does it again.

### Saving every frame

Select **Export all** under the queue, or press Ctrl+Shift+E. The status bar shows how far it is. Frames with a timecode that can't be read are skipped. If the video has no picture at one of the timecodes, FrameGrabber saves the others and tells you which one is missing.

## Saving and opening a queue

Save a queue to go on with it later or to export the same frames again.

- **File › Save queue** (Ctrl+S) asks for a name the first time, and then saves to the same file.
- **File › Save queue as…** (Ctrl+Shift+S) saves it under another name.
- **File › Open queue…** (Ctrl+Shift+O) replaces the queue you have now. It also opens the video the queue was made from.

The file holds the location of the video and the timecodes, not the video or the pictures. If you moved or renamed the video, FrameGrabber can't open it for you. Open the video yourself from its new place, and then save the queue again so that it remembers the new location.

## HDR and Dolby Vision

HDR video has brighter and stronger colors than most screens, documents and web pages can show. A frame taken directly from it looks gray and washed out.

FrameGrabber recognizes HDR10, HLG and Dolby Vision video and converts each frame to normal color, both in the preview and in the saved picture. The preview then shows **HDR → SDR** or **DOLBY VISION → SDR**, and the **Video** panel has a note about it.

- The conversion can't be turned off, and FrameGrabber can't save HDR pictures.
- FrameGrabber relies on what the file says about itself. If that information is missing, the video is treated as normal video, and its frames can look washed out.

## Preferences

Open Preferences with **Edit › Preferences…**, the gear at the top right, or Ctrl+,.

- **Appearance.** Choose a light or dark theme, or **System** to follow Windows. The accent is the color of the main buttons, the timeline and the marks for queued frames. There are seven.
- **Export.** The folder your pictures are saved in.

The theme and accent change right away so you can see them. **OK** keeps your changes, and **Cancel** puts back what you had.

# Updates and help

## Updates

FrameGrabber looks for a new version shortly after it starts and every six hours. When there is one, a dot appears on **Help**, and **Check for Updates…** in that menu becomes **Update to…** with the new version. Nothing is downloaded until you ask for it.

To check yourself, choose **Help › Check for Updates…**.

To install an update:

1. Choose **Help › Update to…**, then **Download and install**. You can keep working. The Help menu shows how far the download is; choose that item if you want to cancel it.
2. When FrameGrabber says the update is ready, select **Install now**. If the queue has changes that aren't saved, FrameGrabber asks about them first.
3. FrameGrabber closes, and Windows asks for permission. After that, the new version opens.

If you select **Later**, the item becomes **Restart to update…** until you close FrameGrabber. The queue doesn't stay open across an update, so save it if you need it.

**Help › What's new** shows what changed in each version, on GitHub.

## Troubleshooting

### FrameGrabber says it needs FFmpeg

FrameGrabber can't read videos without FFmpeg. The installer includes it, so this mostly happens with a copy that wasn't installed. Select **Install** and FrameGrabber gets it for you, or install FrameGrabber again with the installer from GitHub. If it says that a restart is required, close FrameGrabber and open it again.

### A video doesn't open

"Couldn't read" means that FFmpeg can't open the file, or that there is no video in it. Check that the file plays in a video player. If it is still being downloaded or recorded, wait until that is done.

### "Preview unavailable"

The status bar shows the reason. At the very end of a video there may be no picture left. Press Left once or twice to go back to the last one.

### "There is no picture at…"

You exported at a point where the video has no frame, usually its very end, so no file was saved there. Step back a frame with Left and export again. In the queue, add that frame and remove the one without a picture.

### An export failed

Check that the export folder still exists on a drive that is connected, that you may save files there, and that the disk isn't full. You can choose another folder with **Change** in the **Video** panel.

### The colors look gray or washed out

The video is probably HDR, but the file doesn't say so. See [HDR and Dolby Vision](#hdr-and-dolby-vision).

### Steps skip or repeat a frame

FrameGrabber counts frames at the video's average frame rate. Some recordings, often from phones and screen recorders, change their frame rate as they go. In those, a step can show the same frame again or pass over one.

### The update check fails

Check your internet connection and try again. You can always get the newest installer from the [releases page](https://github.com/dgoldwas/FrameGrabber/releases/latest) and install it over the version you have.

## Reporting a problem

Choose **Help › Report a problem…**. Your browser opens a new issue on GitHub with your FrameGrabber version, Windows version and processor type filled in. Describe what happened and send it when you are ready. Nothing is sent before that. You need a GitHub account.

Issues on GitHub can be read by everyone, so leave out anything private, such as names in file paths.

FrameGrabber is made by [Warm Butter Design](https://warmbutter.com).

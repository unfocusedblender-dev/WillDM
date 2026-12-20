# WillDM

A free download manager for Windows 11 and Windows 10 x64. Manage direct files, authorized media and torrents from one desktop app. No WillDM account, paid tier or subscription.

## Get started

1. Open **Releases** and download **WillDM-Setup.exe**. Setup is unsigned. Check the file against the SHA-256 list before running it.
2. Close any previous instance and run setup. It installs for your Windows account and downloads missing tools from their upstream GitHub releases. Allow approximately 400 MB of disk space plus space for your downloads.
3. Launch **WillDM** from Start. Choose **Add download** to paste one or several links. Use **Video link** to choose an available quality for media you are permitted to save, or **Torrent** for a local .torrent file or v1 magnet.

## Chrome and Brave extension

The free companion extension requires the desktop app. The installer puts the extension in the WillDM folder. You can also download **WillDM-Extension.zip** from Releases and extract it to a permanent folder.

1. Open **Settings → Open extension folder** in WillDM.
2. Go to chrome://extensions or brave://extensions. Enable Developer mode and choose **Load unpacked**. Select the folder containing manifest.json.
3. Pin WillDM Integration. Refresh any open video tabs. Right-click the extension to turn off automatic download detection.

This is an unpacked release. For short-lived, signed-in or form-based downloads choose **Keep in browser**. Some files finish in the browser before detection.

## Controls

- **Ctrl+N** adds file links. **Ctrl+V** pastes a link or magnet. **Ctrl+F** searches the library.
- **Priority** chooses which queued file starts when a slot opens. Scheduled starts require WillDM to remain open.
- **Settings** controls the save folder, concurrent files, speed limits and progress windows.
- Direct downloads use up to eight parts on compatible servers. Server support determines whether a paused file can resume. Video and torrent transfers run separately.
- Torrents may upload pieces while downloading. Seeding stops at completion. Reopen the same torrent in the same folder to resume.

## Responsible use and privacy

Only download or share material when you have permission and the service allows it. Respect copyright and access controls. See [Privacy](PRIVACY.md) before enabling integration. The software is provided free of charge without warranty. Third-party tools retain their own licenses.

## Building

Use Windows x64 with .NET Framework 4.8 and PowerShell 7. From the repository root run **./work/wpf-build.ps1**. Run **./test.ps1** with Node.js installed to build and check the queue, transfer engine and extension handoff. The browser extension lives in **outputs/Chrome**.

Setup retrieves [yt-dlp](https://github.com/yt-dlp/yt-dlp), [Deno](https://github.com/denoland/deno), [FFmpeg builds](https://github.com/GyanD/codexffmpeg) and [aria2](https://github.com/aria2/aria2). Versions and SHA-256 checks are in work/wpf/Fetch.cs. These third-party executables are not bundled in the public installer.

### Torrent links

WillDM Setup registers magnet links and .torrent files with Windows. Opening either brings up the Add torrent dialog, even if WillDM is already running. Existing Windows default-app choices may need to be changed through Settings. The browser companion also opens completed .torrent downloads when automatic capture is enabled. Reload an unpacked extension after updating.

### Torrent file selection and queue

Load a torrent file or magnet link to list the contents. Choose individual files or use Select all and Select none. Magnet links need metadata from peers before files can be selected.

Starting a torrent adds it to the persistent download queue. Background closes only its details window. Use Pause, Resume and Priority from the dashboard. WillDM saves the metadata, file selection and download destination. Resume verifies existing torrent pieces. When WillDM closes, torrent transfers are paused; they can be resumed after reopening. Removing a torrent row keeps its payload files.

### Download details and completion action

Download details now opens within the main WillDM window. Use Back to downloads or Escape to return to the list while the transfer continues. Right-click a row for individual settings, scheduling, priority, the file location and link actions. Set a per-download speed limit in Download settings. A value of -1 inherits the global limit, and 0 means unlimited.

Automatically shutting down the PC is optional, off by default and one-time only. Enable it for a running or queued download using the More menu or Settings. After the watched queue completes successfully, WillDM displays a 60-second countdown with Cancel shutdown. Failed or removed jobs cancel the action; paused or active jobs postpone it. The setting resets when WillDM exits.

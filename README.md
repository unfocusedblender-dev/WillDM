# WillDM

**Free download manager for Android and Windows.** Save files and videos for offline use, choose which torrent files to keep, and track transfers in one library. No WillDM account or subscription required. WillDM is free and will remain free.

[**Download Android APK · 0.9.5 preview**](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Android-0.9.5.apk) · [**Download Windows installer**](https://github.com/unfocusedblender-dev/WillDM/releases/latest/download/WillDM-Setup.exe)

## WillDM for Android

<table>
<tr>
<td width="270">
<a href="https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Pulse.mp4"><img src="docs/images/willdm-android.gif" alt="Animated demo of pasting a video link, selecting Hindi audio and 1080p quality, and choosing torrent files" width="240"></a>
</td>
<td valign="middle">

### Save a video for later

1. Tap **+** and paste a link, or share it from your browser.
2. Pick an available audio language and video quality.
3. Tap **Download** and find the saved video in **Library**.

For torrents, select individual files before downloading. Pause and resume torrent transfers from your library.

[**Watch the 30-second demo with sound**](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Pulse.mp4)

[**Get the Android APK**](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Android-0.9.5.apk) · [Installation and checksums](https://github.com/unfocusedblender-dev/WillDM/releases/tag/android-v0.9.5)

</td>
</tr>
</table>

Android 10 or newer · ARM64 or x86-64 · Preview signed with a local test key. [Android guide and source](android/README.md)

## WillDM for Windows

Windows 10 and 11 (x64) · [Windows releases](https://github.com/unfocusedblender-dev/WillDM/releases/latest) · [Installation video](https://github.com/unfocusedblender-dev/WillDM/releases/download/v3.0.8/WillDM-Final.mp4) · [Privacy notice](PRIVACY.md)

![WillDM dashboard with example downloads](docs/images/dashboard.png)

*Example downloads shown for illustration.*

## Windows features

| Feature | What it does |
| --- | --- |
| Direct downloads | Up to eight parallel connections when the server supports range requests. |
| Download queue | Pause, resume, schedule a start and set individual priorities or speed limits. |
| Inline details | View transfer progress, part activity, speed and destination inside the main window. |
| Video downloads | Choose available audio language, quality and format for authorized, unprotected video and supported HLS or DASH manifest links. |
| Torrents | Open BitTorrent v1 magnet links or .torrent files, choose individual files, and manage persistent transfers in the dashboard. |
| Browser integration | Optional Chrome and Brave companion extension. Direct file links are caught before the browser save prompt where possible, with browser fallback. |
| Software updates | Check the latest stable GitHub release, read its changelog and install the verified package from inside WillDM. |
| File organization | New downloads are saved in Video, Music, Documents, Archives, Programs, Images, Torrents or Other folders by default. |
| Background mode | Close the window to keep transfers running in the Windows notification area. Reopen or explicitly exit from the tray icon. |
| Completion action | Manually arm a one-time PC shutdown after the watched queue completes successfully. A 60-second countdown allows cancellation. Off by default. |

Actual speeds, available video formats and resume support depend on the source. Protected streams and restricted or authenticated sources may be unsupported.

## Install WillDM on Windows

1. Open [Releases](https://github.com/unfocusedblender-dev/WillDM/releases/latest) and download **WillDM-Setup.exe**.
2. Compare its SHA-256 with the checksum file if desired. The installer is unsigned.
3. Close any previous WillDM instance, then run the installer. It installs for your Windows account and retrieves missing helper programs from their upstream GitHub releases. Allow approximately 400 MB of disk space plus space for your downloads.
4. Once installation is complete, select **Open WillDM** or find it in the Windows Start menu.

## Update WillDM

From version 3.0.6, select **Check for updates** below the library in the sidebar. Review the new version and release notes, then select **Download & install**. WillDM verifies the installer against the release SHA-256 checksum before launching it. Finish or pause active transfers first. Setup preserves the queue and preferences and reopens WillDM after installation. For older versions, install the latest setup once to enable this feature.

## Connect Chrome or Brave manually

The companion extension requires the desktop app. Installation is currently available as an unpacked extension. Setup puts it in the local WillDM directory. You can also download **WillDM-Extension.zip** from Releases and extract it to a permanent folder.

1. In WillDM, select **Settings → Open extension folder**.
2. Open 'chrome://extensions' in Chrome or 'brave://extensions' in Brave.
3. Enable **Developer mode** and click **Load unpacked**.
4. Choose the folder containing manifest.json. The default location is `%LOCALAPPDATA%\WillDM\Chrome`.
5. Pin **WillDM Integration** to your toolbar. Refresh open video tabs.
6. Direct file links can be caught before the browser starts. For dynamically generated downloads, turn off **Ask where to save each file before downloading** in the browser if you want WillDM's confirmation to appear first. The extension has no access to this browser-wide preference. The extension toolbar context menu opens browser download settings. Restore your preferred setting manually if you remove WillDM.
7. Click a supported download, then choose **Use WillDM** or **Keep in browser**.

Right-click the extension to turn automatic capture on or off. For short-lived, signed-in or form-based downloads choose Keep in browser. Very small files may finish in the browser before detection. Direct-link capture requires access to ordinary HTTP and HTTPS pages. If the extension is disabled or removed, browsers handle links normally. Reload the unpacked extension after updating it.

## Using WillDM

- Close the window to keep WillDM running in the system tray. Double-click its tray icon to reopen it or right-click and select **Exit WillDM** to fully quit. Before a manual installation, exit from the tray. The in-app updater exits automatically.
- New downloads use file-type subfolders under your configured download folder. Existing files and in-progress transfers stay in their original locations. Choose a custom destination per download or disable organization in Settings.
- **Ctrl+N** adds file links. **Ctrl+V** pastes a direct link or magnet. **Ctrl+F** searches your library.
- Choose **Video link** and paste the authorized media URL. Public, unprotected HLS (.m3u8) and DASH (.mpd) manifests can be entered directly when supported by the media engine. Select the audio language, format and resolution. WillDM reuses the available-format metadata from the quality picker when starting the transfer. The updated Chrome and Brave extension warms the format cache while a visible YouTube video plays if WillDM is already running and automatic capture is enabled. The cache is maintained in memory for five minutes. If a stream expires or becomes unavailable, choose Refresh qualities to check again. The video transfer window shows current-stream progress, speed, and remaining time. Minimize it or close it while downloading to keep the transfer running. Reopen from the taskbar or the Video transfers item in the More or system tray menu. Use Stop to stop the transfer. WillDM prefers a uniquely identified original audio track, then a uniquely identified default track. When the source reports multiple ambiguous tracks, choose one before starting.
- Choose **Torrent** or open a magnet link / .torrent file. Magnet links need metadata from peers before file selection is possible. Select the individual files and choose a destination.
- Double-click a download to see its inline details. Back to downloads returns to the dashboard while it continues. Right-click a row for individual options. A speed limit of -1 inherits the global limit. Zero means unlimited.
- Enable one-time PC shutdown manually through Settings or the More menu. Paused or active tracked downloads postpone shutdown. Failed or removed jobs cancel it. You can cancel the countdown at any time.
- Torrents may upload pieces while downloading. Other peers can see your IP address. Seeding stops at completion. Removing a torrent row keeps its payload files.

## Support the project

Enjoying WillDM? The optional **Buy me a coffee** link in the bottom-right corner sends a free virtual coffee as a gesture of appreciation. WillDM occasionally offers this gesture at most once per month, and you can dismiss it with **No, thanks**. Both choices receive a thank-you message. The reminder date is saved locally.

## Responsible use and privacy

Only download or share material when you have permission and the service allows it. Respect copyright and access controls. WillDM does not support DRM circumvention. See [Privacy](PRIVACY.md) before enabling integration. The software is provided free of charge without warranty. Third-party tools retain their own licenses.

## Build and test

Use Windows x64 with .NET Framework 4.8 and PowerShell 7. From the repository root run `./work/wpf-build.ps1`. Run `./test.ps1` with Node.js installed to build and check the queue, transfer engine, torrent metadata and file selection, audio language selection, update package verification, and extension handoff. The browser extension lives in `outputs/Chrome`.

Setup retrieves [yt-dlp](https://github.com/yt-dlp/yt-dlp), [Deno](https://github.com/denoland/deno), [FFmpeg builds](https://github.com/GyanD/codexffmpeg) and [aria2](https://github.com/aria2/aria2). Versions and SHA-256 checks are in `work/wpf/Fetch.cs`. These third-party executables are not bundled in the public installer.




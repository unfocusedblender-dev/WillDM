# WillDM for Android

[**Download APK · 0.9.5**](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Android-0.9.5.apk) · [Release notes and checksums](https://github.com/unfocusedblender-dev/WillDM/releases/tag/android-v0.9.5) · [Watch the demo](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Pulse.mp4)

WillDM is a free download manager for Android 10 or newer on ARM64 and x86-64 devices. This preview uses a local test signing key. Download the APK from the release, open it on your phone and follow the Android installation prompts.

[![WillDM Android video and torrent download demo](../docs/images/willdm-android.gif)](https://github.com/unfocusedblender-dev/WillDM/releases/download/android-v0.9.5/WillDM-Pulse.mp4)

## Using WillDM

Home separates transfers from the last three completed files. Open Library to search or filter, long-press to select entries, or use the overflow button to share a file or copy its link. Removing history keeps completed files. The separate Delete action removes a supported media file after confirmation.

Use + to paste an HTTPS link, import a BitTorrent v1 file or open a supported media page. Android shares and browser download intents are supported. Home keeps the sources under +. Android handles direct download progress and WillDM posts result notifications when enabled. Only save content you have permission to download. Protected streams are unsupported. Video options come from returned formats. When no original track is confirmed, review the audio language before starting. A preferred language that is unavailable requires a choice. Short-lived extraction data may be reused on the same device.

Android DownloadManager handles direct files. WillDM uses a foreground service for one video, audio or torrent at a time. Additional torrent selections can be started manually later. Allow notifications in Settings for controls outside the app. Torrent pause retains partial pieces in private storage. Network loss can trigger a bounded reconnect wait of two minutes per attempt. Video retries may restart a file. Force stop and reboot interrupt media work. Interrupted torrent sessions can normally be resumed from Library.

New files go under Downloads/WillDM. Settings controls category folders and offers three torrent subfolder presets. Post-download seeding is off by default. BitTorrent can upload pieces while downloading. Rate limits apply to torrents. Manual pause is torrent-only. Filter and sort affect the list, not transfer priority.

The browser uses HTTPS WebView tabs. Its optional local history is off by default. Bookmarks persist independently of history. Clearing browser data removes site state and closes tabs. Browser cookies are not exported to the downloader. Some sites require their own app or an authenticated browser session.
## Transfer and browser controls

Use Pause and choose files for a running torrent or Choose files for a paused torrent. Clear individual checkboxes, use the folder controls or Clear all, then save and resume. Overlapping pieces may still be fetched. Only selected payloads are published.

Use the permanent Downloads arrow in the bottom toolbar to list detected audio and video files, or choose Check page for video to request available formats from the media engine. A lower-right shortcut also appears on supported media pages and when an accessible HTML video plays from a direct HTTPS URL. Confirm the source before saving. Encrypted, blob-only, cross-origin embedded players and segmented streams may not offer a download.

The browser menu includes optional domain-based ad blocking and an incognito window. The private window uses a separate WebView process and a fresh profile, disables cookies and DOM storage, and skips local browsing history. Previously used private profile directories are cleaned on the next private session. This is not anonymity or secure erasure. Downloads and deliberate handoffs can remain in the main app. Some sites may fail with cookies disabled. On YouTube, WillDM filters recognized sponsored cards and leaves player controls alone. The blocker does not remove every ad.

The browser menu offers Hide an ad and Undo when blocking is enabled. Tap an unwanted banner to hide it without following the link. This manual change lasts for the current document. Blocking applies to WillDM regular and private WebViews only.

### Filter data

The standalone EasyList snapshot 202612211617 is included unmodified in filters/easylist.txt, from https://easylist.to/easylist/easylist.txt by The EasyList authors under GPL-3.0 or later. WillDM supports a subset of domain, path and CSS rules. Complex rules, third-party constraints, regular expressions and scriptlets are unsupported. See filters/ATTRIBUTION.txt and filters/LICENSE.txt.

The Android package ships the unmodified HaGeZi Multi LIGHT snapshot 2026.1221.1502.29 in filters/light.txt. The standalone domain data and its GPL-3.0 license are included under filters and bundled as assets. Source https://github.com/hagezi/dns-blocklists/blob/main/wildcard/light-onlydomains.txt. This snapshot does not automatically update. Blocking is optional and can affect site functionality. Direct files and format lists depend on the site. Private tabs do not export their cookies to the download engine.

## Build

Use PowerShell 7, JDK 17, the Android 35 platform, and Android Build Tools 35. Pass the installed directories to the build script. Use a dedicated scratch directory for generated files and the local test signing key.

```powershell
./build.ps1 -JavaHome '<JDK 17 root>' -BuildTools '<SDK build-tools/35.0.0>' -AndroidJar '<SDK platforms/android-35/android.jar>' -BuildDirectory '<scratch directory>' -Output '<output directory>/WillDM-Android-0.9.5.apk' -MediaDirectory '<media dependencies>'
```

The resulting APK is signed with a local test key. Keep that key to update a test installation in place. Production releases need a separate release key.


The media dependency folder contains the youtubedl-android 0.18.1 Maven Central library and ffmpeg AARs named library-18.aar and ffmpeg-18.aar, aria2c-18.aar, Apache Commons Compress 1.21 named commons-compress.jar, and the upstream yt-dlp 2026.12.12 zip application named yt-dlp. See the upstream repositories for source and licenses.

- https://github.com/yausername/youtubedl-android
- https://github.com/yt-dlp/yt-dlp
- https://ffmpeg.org/
- https://commons.apache.org/proper/commons-compress/

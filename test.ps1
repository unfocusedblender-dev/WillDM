$ErrorActionPreference="Stop"
. .\work\wpf-build.ps1
$engine=@("work\wpf\Engine.cs","work\wpf\Guard.cs","work\wpf\Dialogs.cs","work\wpf\Palette.cs","work\wpf\Shell.cs","work\wpf\TorrentLaunch.cs","work\wpf\TorrentQueue.cs","work\wpf\TorrentPicker.cs","work\wpf\DetailView.cs","work\wpf\AutoShutdown.cs","work\wpf\AudioTracks.cs","work\wpf\ReleaseUpdate.cs","work\wpf\UpdateDialog.cs","work\wpf\SupportReminder.cs","work\wpf\SupportView.cs","work\wpf\DownloadFolders.cs","work\wpf\Tray.cs","work\wpf\VideoProgress.cs","work\wpf\VideoTransfer.cs","work\wpf\VideoLookup.cs","work\wpf\MoveTransfer.cs")
foreach($test in @("test","guard-test","torrent-queue-test","shutdown-test")){
 $entry=if($test -eq "test"){"Test"}elseif($test -eq "guard-test"){"CheckGuard"}elseif($test -eq "torrent-queue-test"){"TorrentQueueTest"}else{"ShutdownTest"}
 & "$fx\csc.exe" /nologo @refs /r:System.Xaml.dll /r:System.Web.Extensions.dll "/main:$entry" "/out:work\$test.exe" @engine "work\$test.cs"
 if($LASTEXITCODE){throw "Test compile failed"}
}
node work\server.js
if($LASTEXITCODE){throw "Transfer check failed"}
node work\guard-test.cjs
if($LASTEXITCODE){throw "Guard check failed"}
node work\worker-test.cjs
if($LASTEXITCODE){throw "Extension check failed"}



node work\torrent-queue-test.cjs
if($LASTEXITCODE){throw "Torrent queue test failed"}
node work/magnet-metadata-test.cjs
if($LASTEXITCODE){throw "Magnet metadata test failed"}

.\work\shutdown-test.exe
if($LASTEXITCODE){throw "Power-off eligibility test failed"}

& "$fx\csc.exe" /nologo /r:System.Web.Extensions.dll /out:work\audio-tracks-test.exe work\wpf\AudioTracks.cs work\audio-tracks-test.cs
if($LASTEXITCODE){throw "Audio language test compile failed"}
.\work\audio-tracks-test.exe
if($LASTEXITCODE){throw "Audio language test failed"}

& "$fx\csc.exe" /nologo /r:System.Web.Extensions.dll /out:work\update-test.exe work\wpf\ReleaseUpdate.cs work\update-test.cs
if($LASTEXITCODE){throw "Updater test compile failed"}
.\work\update-test.exe
if($LASTEXITCODE){throw "Updater test failed"}

& "$fx\csc.exe" /nologo /out:work\support-test.exe work\wpf\SupportReminder.cs work\support-test.cs
if($LASTEXITCODE){throw "Support reminder test compile failed"}
.\work\support-test.exe
if($LASTEXITCODE){throw "Support reminder test failed"}

& "$fx\csc.exe" /nologo /out:work\folder-test.exe work\wpf\DownloadFolders.cs work\folder-test.cs
if($LASTEXITCODE){throw "Folder test compile failed"}
.\work\folder-test.exe
if($LASTEXITCODE){throw "Folder test failed"}

& "$fx\csc.exe" /nologo /out:work\video-progress-test.exe work\wpf\VideoProgress.cs work\video-progress-test.cs
if($LASTEXITCODE){throw "Video progress compile failed"}
.\work\video-progress-test.exe
if($LASTEXITCODE){throw "Video progress checks failed"}


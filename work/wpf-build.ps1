$ErrorActionPreference="Stop"
$fx="C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("WindowsBase","PresentationCore","PresentationFramework")|ForEach-Object {"/r:$fx\WPF\$_.dll"}
$common=@("/nologo","/optimize","/target:winexe","/platform:x64","/win32manifest:work\wpf\app.manifest","/win32icon:work\WillDM.ico","/resource:work\wpf\Theme.xaml,theme","/r:System.Xaml.dll","/r:System.Web.Extensions.dll")
& "$fx\csc.exe" @refs @common /out:outputs\WillDM.exe work\wpf\Palette.cs work\wpf\Engine.cs work\wpf\Shell.cs work\wpf\Dialogs.cs work\wpf\Guard.cs work\wpf\TorrentLaunch.cs work\wpf\TorrentQueue.cs work\wpf\TorrentPicker.cs work\wpf\DetailView.cs work\wpf\AutoShutdown.cs work\wpf\AudioTracks.cs work\wpf\ReleaseUpdate.cs work\wpf\UpdateDialog.cs work\wpf\SupportReminder.cs work\wpf\SupportView.cs work\wpf\DownloadFolders.cs work\wpf\Tray.cs work\wpf\VideoProgress.cs work\wpf\VideoTransfer.cs work\wpf\VideoLookup.cs work\wpf\MoveTransfer.cs
if($LASTEXITCODE){throw "App failed"}
& "$fx\csc.exe" @refs @common /out:outputs\Bridge.exe work\wpf\Palette.cs work\wpf\Bridge.cs work\wpf\DownloadFolders.cs
if($LASTEXITCODE){throw "Bridge failed"}
Compress-Archive -Path outputs\Chrome,outputs\Bridge.exe,outputs\WillDM.exe -DestinationPath work\payload.zip -Force
& "$fx\csc.exe" @refs @common /r:Microsoft.CSharp.dll /r:System.IO.Compression.dll /resource:work\payload.zip,app /r:System.IO.Compression.FileSystem.dll /out:outputs\WillDM-Setup.exe work\wpf\Palette.cs work\wpf\Wizard.cs work\wpf\Fetch.cs work\wpf\Associations.cs work\wpf\ReleaseUpdate.cs
if($LASTEXITCODE){throw "Setup failed"}







$ErrorActionPreference="Stop"
. .\work\wpf-build.ps1
$engine=@("work\wpf\Engine.cs","work\wpf\Guard.cs","work\wpf\Dialogs.cs","work\wpf\Palette.cs","work\wpf\Shell.cs","work\wpf\TorrentLaunch.cs")
foreach($test in @("test","guard-test")){
 $entry=if($test -eq "test"){"Test"}else{"CheckGuard"}
 & "$fx\csc.exe" /nologo @refs /r:System.Xaml.dll /r:System.Web.Extensions.dll "/main:$entry" "/out:work\$test.exe" @engine "work\$test.cs"
 if($LASTEXITCODE){throw "Test compile failed"}
}
node work\server.js
if($LASTEXITCODE){throw "Transfer check failed"}
node work\guard-test.cjs
if($LASTEXITCODE){throw "Guard check failed"}
node work\worker-test.cjs
if($LASTEXITCODE){throw "Extension check failed"}



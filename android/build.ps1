param(
    [Parameter(Mandatory)][string]$JavaHome,
    [Parameter(Mandatory)][string]$BuildTools,
    [Parameter(Mandatory)][string]$AndroidJar,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$BuildDirectory,
    [Parameter(Mandatory)][string]$MediaDirectory
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$java = Join-Path $JavaHome 'bin/java.exe'
$javac = Join-Path $JavaHome 'bin/javac.exe'
$aapt = Join-Path $BuildTools 'aapt2.exe'
$outputRoot = $BuildDirectory
$BuildDirectory = Join-Path $outputRoot ("stage-" + [guid]::NewGuid().ToString("N"))
$classes = Join-Path $BuildDirectory 'classes'
$gen = Join-Path $BuildDirectory 'gen'
$dex = Join-Path $BuildDirectory 'dex'
New-Item -ItemType Directory -Force $BuildDirectory,$classes,$gen,$dex | Out-Null
$compiled = Join-Path $BuildDirectory 'resources.zip'
$unsigned = Join-Path $BuildDirectory 'unsigned.apk'
$aligned = Join-Path $BuildDirectory 'aligned.apk'
$key = Join-Path $outputRoot 'debug.jks'
& $aapt compile --dir "$PSScriptRoot/res" -o $compiled
& $aapt link -I $AndroidJar --manifest "$PSScriptRoot/AndroidManifest.xml" --java $gen -o $unsigned $compiled
$sources = @(Get-ChildItem "$PSScriptRoot/src",$gen -Recurse -Filter '*.java' | ForEach-Object FullName)
$compress = Join-Path $MediaDirectory 'commons-compress.jar'
& $javac --release 8 -encoding UTF-8 -cp "$AndroidJar;$compress" -d $classes @sources
$bytecode = @(Get-ChildItem $classes -Recurse -Filter '*.class' | ForEach-Object FullName)
& $java -cp "$BuildTools/lib/d8.jar" com.android.tools.r8.D8 --min-api 29 --lib $AndroidJar --output $dex @bytecode $compress
& (Join-Path $JavaHome 'bin/jar.exe') uf $unsigned -C $dex classes.dex
# Keep native executables in the APK's lib directory so Package Manager extracts them.
$mediaStage = Join-Path $BuildDirectory 'media-stage'
$assets = Join-Path $mediaStage 'assets'
New-Item -ItemType Directory -Force $assets | Out-Null
Copy-Item (Join-Path $MediaDirectory 'yt-dlp') (Join-Path $assets 'yt-dlp') -Force
Copy-Item "$PSScriptRoot/filters" $assets -Recurse -Force
foreach ($aar in 'library-18.aar','ffmpeg-18.aar','aria2c-18.aar') {
    & tar.exe -xf (Join-Path $MediaDirectory $aar) -C $mediaStage jni/arm64-v8a jni/x86_64
}
$native = Join-Path $mediaStage 'lib'
New-Item -ItemType Directory -Force $native | Out-Null
foreach ($abi in 'arm64-v8a','x86_64') {
    New-Item -ItemType Directory -Force (Join-Path $native $abi) | Out-Null
    Copy-Item "$mediaStage/jni/$abi/*.so" (Join-Path $native $abi) -Force
}
& (Join-Path $JavaHome 'bin/jar.exe') uf $unsigned -C $mediaStage lib -C $mediaStage assets
& (Join-Path $BuildTools 'zipalign.exe') -f 4 $unsigned $aligned
if (!(Test-Path -LiteralPath $key)) {
    & (Join-Path $JavaHome 'bin/keytool.exe') -genkeypair -keystore $key -storepass android -keypass android -alias androiddebugkey -dname 'CN=WillDM Local Debug' -keyalg RSA -keysize 2048 -validity 3650
}
& $java -jar "$BuildTools/lib/apksigner.jar" sign --ks $key --ks-pass pass:android --key-pass pass:android --out $Output $aligned
& $java -jar "$BuildTools/lib/apksigner.jar" verify --verbose $Output

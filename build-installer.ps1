$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$appProject = Join-Path $root "src\FrameForge.App\FrameForge.App.csproj"
$setupSource = Join-Path $root "installer\SetupApp.cs"
$iconPath = Join-Path $root "src\FrameForge.App\Assets\frame.ico"

$stageRoot = Join-Path $root "obj\installer"
$payloadStage = Join-Path $stageRoot "payload"
$payloadZip = Join-Path $stageRoot "FramePayload.zip"
$releaseDir = Join-Path $root "release"
$setupExe = Join-Path $releaseDir "Frame-Setup.exe"
$oldSetupExe = Join-Path $releaseDir "FrameForge-Setup.exe"

$cscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$netFxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $netFxDir "WPF"

if (-not (Test-Path $cscPath)) {
    throw "Required compiler not found: $cscPath"
}

if (Test-Path $stageRoot) {
    Remove-Item -Path $stageRoot -Recurse -Force
}

New-Item -ItemType Directory -Path $payloadStage -Force | Out-Null
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null

dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $payloadStage

if ($LASTEXITCODE -ne 0) {
    throw "Self-contained publish failed with exit code $LASTEXITCODE"
}

$refs = @(
    (Join-Path $wpfDir "PresentationFramework.dll"),
    (Join-Path $wpfDir "PresentationCore.dll"),
    (Join-Path $wpfDir "WindowsBase.dll"),
    (Join-Path $netFxDir "System.Xaml.dll"),
    (Join-Path $netFxDir "System.IO.Compression.dll"),
    (Join-Path $netFxDir "System.IO.Compression.FileSystem.dll"),
    (Join-Path $netFxDir "System.Windows.Forms.dll")
)

$refArgs = $refs | ForEach-Object { "/reference:$_" }

$uninstallExe = Join-Path $payloadStage "Uninstall.exe"
& $cscPath /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ "/win32icon:$iconPath" "/out:$uninstallExe" @refArgs $setupSource
if ($LASTEXITCODE -ne 0) {
    throw "Uninstall compilation failed with exit code $LASTEXITCODE"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path $payloadZip) {
    Remove-Item -Path $payloadZip -Force
}
[System.IO.Compression.ZipFile]::CreateFromDirectory($payloadStage, $payloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

if (Test-Path $setupExe) {
    Remove-Item -Path $setupExe -Force
}
if (Test-Path $oldSetupExe) {
    Remove-Item -Path $oldSetupExe -Force
}
& $cscPath /nologo /utf8output /codepage:65001 /target:winexe /platform:x64 /optimize+ "/win32icon:$iconPath" "/resource:$payloadZip,FramePayload.zip" "/out:$setupExe" @refArgs $setupSource
if ($LASTEXITCODE -ne 0) {
    throw "Installer compilation failed with exit code $LASTEXITCODE"
}

Remove-Item -Path $stageRoot -Recurse -Force

$sizeMb = [Math]::Round((Get-Item $setupExe).Length / 1MB, 2)
Write-Output "Installer created: $setupExe ($sizeMb MB)"

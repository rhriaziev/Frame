$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$project = Join-Path $root "src\FrameForge.App\FrameForge.App.csproj"
$distDir = Join-Path $root "dist"
$exePath = Join-Path $distDir "Frame.exe"
$shortcutPath = Join-Path $root "Frame.lnk"
$oldShortcut = Join-Path $root "FrameForge.lnk"

if (Test-Path $distDir) {
    Remove-Item -Path $distDir -Recurse -Force
}

if (Test-Path $oldShortcut) {
    Remove-Item -Path $oldShortcut -Force
}

dotnet publish $project -c Release -r win-x64 --self-contained false -p:DebugType=none -p:DebugSymbols=false -o $distDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = $distDir
$shortcut.IconLocation = "$exePath,0"
$shortcut.Description = "Frame"
$shortcut.Save()

Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class ShellIconRefresh {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
}
"@
[ShellIconRefresh]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
$ie4uinit = Join-Path $env:SystemRoot "System32\ie4uinit.exe"
if (Test-Path $ie4uinit) {
    Start-Process -FilePath $ie4uinit -ArgumentList "-show" -WindowStyle Hidden -Wait -ErrorAction SilentlyContinue
}

Write-Output "Published: $exePath"
Write-Output "Shortcut:  $shortcutPath"

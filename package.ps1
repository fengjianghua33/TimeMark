$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"
$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fwDir "WPF"
$csc = Join-Path $fwDir "csc.exe"

$distDir = Join-Path $PSScriptRoot "dist"
New-Item -ItemType Directory -Force -Path $distDir | Out-Null

# 1. Build clean standalone TimeMark payload exe
$payloadExe = Join-Path $distDir "_payload_TimeMark.exe"
& (Join-Path $PSScriptRoot "build.ps1") -OutName "dist\_payload_TimeMark.exe"

# Update root TimeMark.exe if not currently locked by running instance
try {
    Copy-Item -Path $payloadExe -Destination (Join-Path $PSScriptRoot "TimeMark.exe") -Force -ErrorAction Stop
} catch {
    Write-Host "Note: Root TimeMark.exe is currently running; installer still uses latest compiled payload."
}

# 2. Build Single-File Graphical Installer: TimeMark_时笺_Setup_v1.0.exe
$icoFile = Join-Path $PSScriptRoot "assets\TimeMark.ico"
$setupExe = Join-Path $distDir "TimeMark_时笺_Setup_v1.0.exe"
$setupSrc = Join-Path $PSScriptRoot "installer\SetupProgram.cs"

& $csc /nologo /target:winexe /optimize+ /utf8output `
    /win32manifest:"$PSScriptRoot\src\app.manifest" `
    /win32icon:"$icoFile" `
    /resource:"$payloadExe,Payload.TimeMark.exe" `
    /resource:"$icoFile,TimeMark.ico" `
    /out:$setupExe `
    /r:"$wpfDir\PresentationFramework.dll" `
    /r:"$wpfDir\PresentationCore.dll" `
    /r:"$wpfDir\WindowsBase.dll" `
    /r:"$fwDir\System.Xaml.dll" `
    /r:"$fwDir\System.Windows.Forms.dll" `
    $setupSrc

if ($LASTEXITCODE -ne 0) {
    throw "Installer compilation failed with exit code $LASTEXITCODE"
}

# 3. Also create a clean Portable ZIP (TimeMark_时笺_绿色免安装版_v1.0.zip) without personal data
$stageDir = Join-Path $distDir "_portable_stage\TimeMark_时笺"
if (Test-Path (Join-Path $distDir "_portable_stage")) {
    Remove-Item (Join-Path $distDir "_portable_stage") -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null
Copy-Item -Path $payloadExe -Destination (Join-Path $stageDir "TimeMark.exe") -Force

$zipPath = Join-Path $distDir "TimeMark_时笺_绿色免安装版_v1.0.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path $stageDir -DestinationPath $zipPath -Force

# Cleanup temp staging
Remove-Item $payloadExe -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $distDir "_portable_stage") -Recurse -Force -ErrorAction SilentlyContinue

Get-ChildItem $distDir | Select-Object Name, Length, LastWriteTime

param(
    [string]$OutName = "TimeMark.exe"
)
$ErrorActionPreference = "Stop"
$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fwDir "WPF"
$csc = Join-Path $fwDir "csc.exe"

$outExe = Join-Path $PSScriptRoot $OutName
$icoFile = Join-Path $PSScriptRoot "assets\TimeMark.ico"
$ffBgFile = Join-Path $PSScriptRoot "assets\FireflyBg.jpg"
$sources = @(
    (Join-Path $PSScriptRoot "src\Program.cs"),
    (Join-Path $PSScriptRoot "src\Models.cs"),
    (Join-Path $PSScriptRoot "src\UiHelpers.cs"),
    (Join-Path $PSScriptRoot "src\ReminderService.cs"),
    (Join-Path $PSScriptRoot "src\HelpManualWindow.cs"),
    (Join-Path $PSScriptRoot "src\TemplateManagerWindows.cs"),
    (Join-Path $PSScriptRoot "src\DialogWindows.cs"),
    (Join-Path $PSScriptRoot "src\SchedulePage.cs"),
    (Join-Path $PSScriptRoot "src\TodoPage.cs"),
    (Join-Path $PSScriptRoot "src\MainWindow.cs")
)

& $csc /nologo /target:winexe /optimize+ /utf8output `
    /win32manifest:"$PSScriptRoot\src\app.manifest" `
    /win32icon:"$icoFile" `
    /resource:"$icoFile,TimeMark.ico" `
    /resource:"$ffBgFile,FireflyBg.jpg" `
    /out:$outExe `
    /r:"$wpfDir\PresentationFramework.dll" `
    /r:"$wpfDir\PresentationCore.dll" `
    /r:"$wpfDir\WindowsBase.dll" `
    /r:"$fwDir\System.Xaml.dll" `
    /r:"$fwDir\System.Windows.Forms.dll" `
    /r:"$fwDir\System.Drawing.dll" `
    /r:"$fwDir\System.Web.Extensions.dll" `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}
Write-Host "Build succeeded: $outExe"
Get-Item $outExe | Select-Object Name, Length, LastWriteTime

param([switch]$BuildOnly, [string]$DisplayName, [string]$Suite)
$ErrorActionPreference = 'Stop'
$workspace = Split-Path -Parent $PSScriptRoot
$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$windowsMetadata = Join-Path $env:WINDIR 'System32\WinMetadata'
New-Item -ItemType Directory -Path (Join-Path $workspace '.verification') -Force | Out-Null
$sourceFiles = @(Get-ChildItem -LiteralPath (Join-Path $workspace 'src') -Filter '*.cs' -Recurse -File | Sort-Object FullName | ForEach-Object FullName)
$regressionExe = if ($Suite -eq 'version22') { "$workspace\.verification\WorkspaceTests.exe" } else { "$workspace\.verification\Regression.exe" }
$argsForCompiler = @(
    '/nologo', '/target:exe', '/main:DesktopHover.Regression', '/define:REGRESSION', '/platform:x64', '/optimize+', '/codepage:65001',
    "/out:$regressionExe",
    "/resource:$workspace\assets\DesktopHover.ico,DesktopHover.ico",
    '/r:System.dll', '/r:System.Core.dll', '/r:Microsoft.CSharp.dll',
    '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Xaml.dll',
    '/r:System.Xml.dll', '/r:System.IO.Compression.dll',
    "/r:$framework\WPF\WindowsBase.dll", "/r:$framework\WPF\PresentationCore.dll",
    "/r:$framework\WPF\UIAutomationClient.dll", "/r:$framework\WPF\UIAutomationTypes.dll",
    "/r:$framework\System.Runtime.dll", "/r:$framework\System.Runtime.WindowsRuntime.dll",
    "/r:$windowsMetadata\Windows.Media.winmd", "/r:$windowsMetadata\Windows.Graphics.winmd",
    "/r:$windowsMetadata\Windows.UI.winmd",
    "/r:$framework\System.Runtime.InteropServices.WindowsRuntime.dll",
    "/r:$windowsMetadata\Windows.Data.winmd", "/r:$windowsMetadata\Windows.Foundation.winmd", "/r:$windowsMetadata\Windows.Storage.winmd"
) + $sourceFiles + @(Get-ChildItem -LiteralPath (Join-Path $workspace 'tests') -Filter 'Regression*.cs' -File | Sort-Object FullName | ForEach-Object FullName)
& "$framework\csc.exe" @argsForCompiler
if ($LASTEXITCODE -ne 0) { throw 'Regression harness compilation failed.' }
# The installer copies the tracked portable EXE, while the tests use a fresh build.
$portable = Join-Path $workspace 'DesktopHover.exe'
if (Test-Path -LiteralPath $portable -PathType Leaf) {
    $current = [Diagnostics.FileVersionInfo]::GetVersionInfo($portable)
    $source = [Diagnostics.FileVersionInfo]::GetVersionInfo($regressionExe)
    if ($current.ProductVersion -ne $source.ProductVersion -or $current.FileVersion -ne $source.FileVersion) {
        Write-Warning "DesktopHover.exe is version $($current.ProductVersion), source is $($source.ProductVersion). Run .\build.ps1 before installing or releasing."
    }
}
if ($BuildOnly) { return }
$previousDisplay = $env:DESKTOPHOVER_TEST_DISPLAY
try {
    $env:DESKTOPHOVER_TEST_DISPLAY = $DisplayName
    & $regressionExe "$workspace\.verification\regression" $Suite
} finally {
    $env:DESKTOPHOVER_TEST_DISPLAY = $previousDisplay
}
if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }


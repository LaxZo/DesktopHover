param([string]$Tag, [switch]$SkipTests, [string]$DisplayName, [switch]$FullSuite)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $root 'src\App\AppInfo.cs') -Raw
if ($source -notmatch 'const string Version = "([0-9]+(?:\.[0-9]+){1,2})"') { throw 'No source version.' }
$version = $Matches[1]
if (!$Tag) { $Tag = "v$version" }
if ($Tag -cne "v$version") { throw "Tag $Tag does not match v$version." }
$folder = Join-Path $root ".verification\release\$Tag"
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$exe = Join-Path $folder 'DesktopHover.exe'
& (Join-Path $PSScriptRoot 'build.ps1') -OutputPath $exe
function Assert-DesktopHoverVersion([string]$Path) {
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($Path)
    if ($info.ProductVersion -cne $version -or $info.FileVersion -cne "$version.0") {
        throw "Version mismatch in $Path. Rebuild the portable application first."
    }
}
Assert-DesktopHoverVersion $exe
Assert-DesktopHoverVersion (Join-Path $root 'DesktopHover.exe')
if (!$SkipTests) {
    $suite = if ($FullSuite) { '' } else { 'ci' }
    & (Join-Path $PSScriptRoot 'test.ps1') -DisplayName $DisplayName -Suite $suite
}
$notes = Join-Path $root "docs\releases\$Tag.md"
$description = Get-Content -LiteralPath $notes -Raw -Encoding UTF8
if (!$description.StartsWith("# Desktop Hover $Tag") -or $description -match '[\u0100-\u0101\u010C\u010D\u0112\u0113\u0122\u0123\u012A\u012B\u0136\u0137\u013B\u013C\u0145\u0146\u0160\u0161\u016A\u016B\u017D\u017E]') {
    throw 'Check the English release description and version.'
}
# Use the same signed-off bytes for the repository download, ZIP and both hashes.
Copy-Item -LiteralPath $exe -Destination (Join-Path $root 'DesktopHover.exe') -Force
$zip = Join-Path $folder "DesktopHover-$Tag-win-x64.zip"
Compress-Archive -LiteralPath @($exe,(Join-Path $root 'LICENSE'),(Join-Path $root 'THIRD-PARTY-NOTICES.md')) -DestinationPath $zip -Force
$lines = foreach ($file in @($exe,$zip)) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path -Leaf $file)"
}
Set-Content -LiteralPath (Join-Path $folder 'SHA256SUMS.txt') -Value $lines -Encoding ASCII
[IO.File]::WriteAllText((Join-Path $folder 'RELEASE.md'), ($description.TrimEnd() + "`r`n`r`n## SHA-256`r`n`r`n" + (($lines | ForEach-Object { "    $_" }) -join "`r`n") + "`r`n"), [Text.UTF8Encoding]::new($false))
Write-Output "Verified $Tag at $folder"

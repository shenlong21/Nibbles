<#
.SYNOPSIS
Publishes Nibbles for Windows and zips it, ready to hand out: artifacts/package/nibbles-<version>-<runtime>.zip.

.DESCRIPTION
Publishes the app self-contained and ahead-of-time compiled (as src/Nibbles.App's publish settings say), so the zip needs
nothing installed, then zips the folder. It tags nothing, releases nothing and uploads nothing; the version is the one
Directory.Build.props sets.

.PARAMETER Runtime
The runtime to publish for (win-x64 by default; win-arm64 also works).

.EXAMPLE
./scripts/package.ps1
#>
param(
    [string] $Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
[xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
$version = ($props.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $version) {
    throw 'Directory.Build.props sets no Version.'
}

$name = "nibbles-$version-$Runtime"
$out = Join-Path $root 'artifacts/package'
$folder = Join-Path $out $name
$zip = Join-Path $out "$name.zip"

# A folder left from an earlier run would put stale files in the zip.
if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
if (Test-Path $zip) { Remove-Item -Force $zip }

dotnet publish (Join-Path $root 'src/Nibbles.App/Nibbles.App.csproj') -c Release -r $Runtime -o $folder
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed ($LASTEXITCODE)."
}

# Debug symbols stay out of what is handed out.
Get-ChildItem $folder -Recurse -Filter *.pdb | Remove-Item -Force
foreach ($notice in 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'README.md') {
    Copy-Item (Join-Path $root $notice) $folder
}

Compress-Archive -Path (Join-Path $folder '*') -DestinationPath $zip
$size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Packaged $zip ($size MB)."

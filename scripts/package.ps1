<#
.SYNOPSIS
Publishes Nibbles and packs it, ready to hand out: artifacts/package/nibbles-<version>-<runtime>.zip for Windows,
.tar.gz for Linux (a tar keeps the program's executable flag, which a zip loses).

.DESCRIPTION
Publishes the app self-contained and ahead-of-time compiled (as src/Nibbles.App's publish settings say), so the zip needs
nothing installed, then packs the folder. It tags nothing, releases nothing and uploads nothing; the version is the one
Directory.Build.props sets.

.PARAMETER Runtime
The runtime to publish for: by default the one of the system it runs on (win-x64, linux-x64). win-arm64 and
linux-arm64 also work, and linux-x64 can be published from Windows.

.EXAMPLE
./scripts/package.ps1
./scripts/package.ps1 -Runtime linux-x64
#>
param(
    [string] $Runtime = [System.Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier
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
$linux = $Runtime.StartsWith('linux-')
$zip = Join-Path $out ($linux ? "$name.tar.gz" : "$name.zip")

# A folder left from an earlier run would put stale files in the zip.
if (Test-Path $folder) { Remove-Item -Recurse -Force $folder }
if (Test-Path $zip) { Remove-Item -Force $zip }

dotnet publish (Join-Path $root 'src/Nibbles.App/Nibbles.App.csproj') -c Release -r $Runtime -o $folder
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed ($LASTEXITCODE)."
}

# Debug symbols stay out of what is handed out.
Get-ChildItem $folder -Recurse -Filter *.pdb | Remove-Item -Force
foreach ($notice in 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'README.md', 'CHANGELOG.md') {
    Copy-Item (Join-Path $root $notice) $folder
}

if ($linux) {
    # Written by .NET's own tar, the same on Windows and Linux. Published on Windows, no file carries the executable
    # flag, so the program's is set here; the rest are read and written by their owner, read by others.
    $stream = [IO.File]::Create($zip)
    $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionLevel]::Optimal)
    $tar = [Formats.Tar.TarWriter]::new($gzip, [Formats.Tar.TarEntryFormat]::Pax, $false)
    try {
        foreach ($file in Get-ChildItem $folder -Recurse -File) {
            $inside = [IO.Path]::GetRelativePath($folder, $file.FullName).Replace([IO.Path]::DirectorySeparatorChar, '/')
            $entry = [Formats.Tar.PaxTarEntry]::new([Formats.Tar.TarEntryType]::RegularFile, $inside)
            $entry.Mode = $inside -eq 'nibbles' ? [IO.UnixFileMode]493 : [IO.UnixFileMode]420  # 0755, 0644
            $entry.ModificationTime = $file.LastWriteTimeUtc
            $data = $file.OpenRead()
            try {
                $entry.DataStream = $data
                $tar.WriteEntry($entry)
            }
            finally {
                $data.Dispose()
            }
        }
    }
    finally {
        $tar.Dispose()
        $gzip.Dispose()
        $stream.Dispose()
    }
}
else {
    Compress-Archive -Path (Join-Path $folder '*') -DestinationPath $zip
}
$size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Packaged $zip ($size MB)."

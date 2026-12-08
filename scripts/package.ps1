<#
.SYNOPSIS
Publishes Nibbles and packs it, ready to hand out, into artifacts/package/<runtime>/release.

.DESCRIPTION
Publishes the app self-contained and ahead-of-time compiled (as src/Nibbles.App's publish settings say), so what comes out
needs nothing installed. It tags nothing, releases nothing and uploads nothing; the version is the one
Directory.Build.props sets.

For Windows:
  Nibbles-<runtime>-Setup.exe         the installer (per user, no administrator), whose copy updates itself
  Nibbles-<runtime>-portable.zip      the app to unpack anywhere, which only says when a newer one is out
  NibblesIDE-<version>-<runtime>-full.nupkg and releases.<runtime>.json
                                      what an installed copy downloads to update itself
The installer is made by Velopack's vpk (dotnet-tools.json), which runs on Windows.

For Linux: Nibbles-<runtime>.tar.gz (a tar keeps the program's executable flag, which a zip loses).

.PARAMETER Runtime
The runtime to publish for: by default the one of the system it runs on (win-x64, linux-x64). win-arm64 and
linux-arm64 also work, and linux-x64 can be published from Windows.

.PARAMETER Version
Another version than Directory.Build.props sets, to try an update with.

.EXAMPLE
./scripts/package.ps1
./scripts/package.ps1 -Runtime linux-x64
#>
param(
    [string] $Runtime = [System.Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier,
    [string] $Version
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
if (-not $Version) {
    [xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
    $Version = ($props.Project.PropertyGroup | Where-Object { $_.PSObject.Properties['Version'] } | Select-Object -First 1).Version
    if (-not $Version) {
        throw 'Directory.Build.props sets no Version.'
    }
}

$linux = $Runtime.StartsWith('linux-')
$work = Join-Path $root "artifacts/package/$Runtime"
$publish = Join-Path $work 'publish'
$release = Join-Path $work 'release'
$velopack = Join-Path $work 'velopack'

# What an earlier run left would put stale files in the package.
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
New-Item -ItemType Directory -Force $release | Out-Null

dotnet publish (Join-Path $root 'src/Nibbles.App/Nibbles.App.csproj') -c Release -r $Runtime -o $publish "-p:Version=$Version"
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed ($LASTEXITCODE)."
}

# Debug symbols stay out of what is handed out.
Get-ChildItem $publish -Recurse -Filter *.pdb | Remove-Item -Force
foreach ($notice in 'LICENSE', 'THIRD_PARTY_NOTICES.md', 'README.md', 'CHANGELOG.md') {
    Copy-Item (Join-Path $root $notice) $publish
}

if ($linux) {
    # Written by .NET's own tar, the same on Windows and Linux. Published on Windows, no file carries the executable
    # flag, so the program's is set here; the rest are read and written by their owner, read by others.
    $stream = [IO.File]::Create((Join-Path $release "Nibbles-$Runtime.tar.gz"))
    $gzip = [IO.Compression.GZipStream]::new($stream, [IO.Compression.CompressionLevel]::Optimal)
    $tar = [Formats.Tar.TarWriter]::new($gzip, [Formats.Tar.TarEntryFormat]::Pax, $false)
    try {
        foreach ($file in Get-ChildItem $publish -Recurse -File) {
            $inside = [IO.Path]::GetRelativePath($publish, $file.FullName).Replace([IO.Path]::DirectorySeparatorChar, '/')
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
    # Before vpk, so the portable copy has none of the installer's files and knows it is not installed.
    Compress-Archive -Path (Join-Path $publish '*') -DestinationPath (Join-Path $release "Nibbles-$Runtime-portable.zip")

    Push-Location $root
    try {
        dotnet tool restore
        if ($LASTEXITCODE -ne 0) {
            throw "dotnet tool restore failed ($LASTEXITCODE)."
        }
        # The pack's id is not "Nibbles": it names the folder under %LocalAppData% that uninstalling empties, and
        # %LocalAppData%\Nibbles is where the language servers are kept.
        dotnet vpk pack --skip-updates --packId NibblesIDE --packVersion $Version --packTitle Nibbles --packAuthors shenlong21 `
            --packDir $publish --mainExe nibbles.exe --icon (Join-Path $root 'src/Nibbles.App/Assets/Icon.ico') `
            --runtime $Runtime --channel $Runtime --shortcuts StartMenuRoot --noPortable --outputDir $velopack
        if ($LASTEXITCODE -ne 0) {
            throw "vpk pack failed ($LASTEXITCODE)."
        }
    }
    finally {
        Pop-Location
    }

    $setup = @(Get-ChildItem $velopack -Filter '*-Setup.exe')
    if ($setup.Count -ne 1) {
        throw "vpk was to write one Setup.exe in $velopack, and wrote $($setup.Count)."
    }
    Copy-Item $setup[0].FullName (Join-Path $release "Nibbles-$Runtime-Setup.exe")
    # The names the app asks the release for (VelopackUpdater).
    Copy-Item (Join-Path $velopack "NibblesIDE-$Version-$Runtime-full.nupkg") $release
    Copy-Item (Join-Path $velopack "releases.$Runtime.json") $release
}

foreach ($file in Get-ChildItem $release -File) {
    Write-Host ('Packaged {0} ({1} MB).' -f $file.FullName, [math]::Round($file.Length / 1MB, 1))
}

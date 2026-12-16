<#
.SYNOPSIS
Makes the README's pictures and its GIF into docs/images, from the made-up demo folder in docs/demo.

.DESCRIPTION
Runs the picture tests (tests/Nibbles.Tests/Window/ReadmePictures.cs, category "Pictures"), which draw the window headless and
write hero.png, problem-card.png, git.png, server-explorer.png, markdown-preview.png, themes.png and social.png, and the
frames of the film. ffmpeg then puts the frames together as nibbles.gif. No screen is recorded and no window shows.

The tests copy the demo to the system drive's root (NIBBLES_DEMO_ROOT moves it) so that no prompt or path in a picture holds a
person's name, and take it away again. They need PowerShell Editor Services, installed as Nibbles installs it. Windows only.
Make them again when the look changes, not at every release.

.PARAMETER Ffmpeg
The ffmpeg program: by default NIBBLES_FFMPEG, else the one on the PATH.

.EXAMPLE
$env:NIBBLES_FFMPEG = 'D:\tools\ffmpeg\bin\ffmpeg.exe'
./scripts/pictures.ps1
#>
param(
    [string] $Ffmpeg = $env:NIBBLES_FFMPEG
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ($PSVersionTable.PSEdition -eq 'Core' -and -not $IsWindows) {
    throw 'The pictures are made on Windows: the scenes run PowerShell.'
}

$root = Split-Path -Parent $PSScriptRoot
if (-not $Ffmpeg) {
    $found = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($found) { $Ffmpeg = $found.Source }
}
if (-not $Ffmpeg -or -not (Test-Path $Ffmpeg)) {
    throw 'ffmpeg was not found. Put it on the PATH, or set NIBBLES_FFMPEG (or pass -Ffmpeg) to the path of its ffmpeg.exe.'
}

$work = Join-Path $root 'artifacts/pictures'
$images = Join-Path $root 'docs/images'
$film = Join-Path $work 'frames/film.txt'
$gif = Join-Path $images 'nibbles.gif'

# What an earlier run left would put stale frames in the film.
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
New-Item -ItemType Directory -Force $work, $images | Out-Null

$env:NIBBLES_PICTURES = $images
try {
    dotnet test (Join-Path $root 'tests/Nibbles.Tests') -c Release --filter 'Category=Pictures'
    if ($LASTEXITCODE -ne 0) {
        throw "The picture tests failed ($LASTEXITCODE)."
    }
}
finally {
    Remove-Item Env:NIBBLES_PICTURES -ErrorAction SilentlyContinue
}
if (-not (Test-Path $film)) {
    throw "The film's list of frames was not written: $film"
}

$filter = 'fps=10,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle'
& $Ffmpeg -y -hide_banner -loglevel error -f concat -safe 0 -i $film -vf $filter -loop 0 $gif
if ($LASTEXITCODE -ne 0) {
    throw "ffmpeg failed ($LASTEXITCODE)."
}

$limit = 1MB * 3
$names = 'hero.png', 'problem-card.png', 'git.png', 'server-explorer.png', 'markdown-preview.png', 'themes.png', 'social.png', 'nibbles.gif'
foreach ($name in $names) {
    $file = Join-Path $images $name
    if (-not (Test-Path $file)) {
        throw "$name was not made."
    }
    '{0,-24}{1,10:N0} bytes' -f $name, (Get-Item $file).Length
}
if ((Get-Item $gif).Length -ge $limit) {
    throw 'nibbles.gif is 3 MB or more: shorten the film or its size in scripts/pictures.ps1, so that GitHub shows it quickly.'
}

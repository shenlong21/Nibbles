#Requires -Version 7.0
<#
.SYNOPSIS
Makes the pictures and the film the README and the site show, into site/assets/images, from the made-up demo folder in docs/demo.

.DESCRIPTION
Runs the picture tests (tests/Nibbles.Tests/Window/ReadmePictures.cs, category "Pictures"), which draw the window headless and
write PNGs into artifacts/pictures: the opening in every built-in theme's every variant (opening/), the five steps of the story
(find, open, save, check, commit), each at 1x, 2x and as narrow as a phone, social.png, and the frames of the film. ffmpeg then
turns the PNGs into WebP (256 colours, lossless, so that the text stays crisp) and the frames into film.gif and film.mp4. No
screen is recorded and no window shows.

The tests copy the demo to the system drive's root (NIBBLES_DEMO_ROOT moves it) so that no prompt or path in a picture holds a
person's name, and take it away again. They need PowerShell Editor Services, installed as Nibbles installs it. Windows only, in
PowerShell 7. Make them again when the look changes, or the sentence of the README, not at every release.

.PARAMETER Ffmpeg
The ffmpeg program, with libwebp and libx264: by default NIBBLES_FFMPEG, else the one on the PATH.

.PARAMETER Filter
Parts of the names of the scenes to take again, leaving the other pictures as they are: Finding, Opening_the_file, Saving,
Running_the, Committing, The_film, The_social, The_opening. Without it, everything is made.

.EXAMPLE
$env:NIBBLES_FFMPEG = 'D:\tools\ffmpeg\bin\ffmpeg.exe'
./scripts/pictures.ps1

.EXAMPLE
./scripts/pictures.ps1 -Filter Committing, The_social
#>
param(
    [string] $Ffmpeg = $env:NIBBLES_FFMPEG,
    [string[]] $Filter
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if (-not $IsWindows) {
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
$encoders = & $Ffmpeg -hide_banner -encoders | Out-String
foreach ($needed in 'libwebp', 'libx264') {
    if ($encoders -notmatch "\s$needed\s") {
        throw "This ffmpeg has no $needed. A full build of ffmpeg has it."
    }
}

$work = Join-Path $root 'artifacts/pictures'
$images = Join-Path $root 'site/assets/images'
$film = Join-Path $work 'frames/film.txt'

# What an earlier run left would put stale frames in the film, and stale pictures among the new.
if (Test-Path $work) { Remove-Item -Recurse -Force $work }
New-Item -ItemType Directory -Force $work, $images | Out-Null

$tests = 'Category=Pictures'
if ($Filter) {
    $tests += '&(' + (($Filter | ForEach-Object { "FullyQualifiedName~$_" }) -join '|') + ')'
}
$env:NIBBLES_PICTURES = $work
try {
    dotnet test (Join-Path $root 'tests/Nibbles.Tests') -c Release --filter $tests
    if ($LASTEXITCODE -ne 0) {
        throw "The picture tests failed ($LASTEXITCODE)."
    }
}
finally {
    Remove-Item Env:NIBBLES_PICTURES -ErrorAction SilentlyContinue
}

# Everything made again: the old looks and steps go first, so that none is left that no scene makes now.
if (-not $Filter) {
    Get-ChildItem $images -Recurse -File -Include '*.webp', '*.gif', '*.mp4', '*.png' | Remove-Item -Force
}

$stills = @(Get-ChildItem $work -Recurse -File -Filter '*.png' |
    Where-Object { $_.Directory.Name -ne 'frames' -and $_.Name -notlike 'social*' })
$throttle = [Math]::Max(2, [Math]::Floor([Environment]::ProcessorCount / 2))
$stills | ForEach-Object -ThrottleLimit $throttle -Parallel {
    $relative = [IO.Path]::GetRelativePath($using:work, $_.FullName)
    $target = Join-Path $using:images ([IO.Path]::ChangeExtension($relative, '.webp'))
    New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
    # The window's colours are few: 256 of them, kept without loss, weigh less than a lossy picture and blur no letter.
    $colours = 'split[a][b];[a]palettegen=max_colors=256:reserve_transparent=0[p];[b][p]paletteuse=dither=none'
    & $using:Ffmpeg -y -hide_banner -loglevel error -i $_.FullName -vf $colours -c:v libwebp -lossless 1 -quality 100 -compression_level 6 $target
    if ($LASTEXITCODE -ne 0) {
        throw "ffmpeg failed on $relative ($LASTEXITCODE)."
    }
}

$social = Join-Path $work 'social.png'
if (Test-Path $social) {
    Copy-Item $social (Join-Path $images 'social.png') -Force
}

if (Test-Path $film) {
    $gif = 'fps=10,scale=920:-1:flags=lanczos,split[a][b];[a]palettegen=stats_mode=diff[p];[b][p]paletteuse=dither=none:diff_mode=rectangle'
    & $Ffmpeg -y -hide_banner -loglevel error -f concat -safe 0 -i $film -vf $gif -loop 0 (Join-Path $images 'film.gif')
    if ($LASTEXITCODE -ne 0) {
        throw "ffmpeg failed on the GIF ($LASTEXITCODE)."
    }
    & $Ffmpeg -y -hide_banner -loglevel error -f concat -safe 0 -i $film -vf 'fps=25,format=yuv420p' -c:v libx264 -preset veryslow -tune animation -crf 20 -movflags +faststart -an (Join-Path $images 'film.mp4')
    if ($LASTEXITCODE -ne 0) {
        throw "ffmpeg failed on the MP4 ($LASTEXITCODE)."
    }
}
elseif (-not $Filter) {
    throw "The film's list of frames was not written: $film"
}

# Every picture that should be there, and what each may weigh: the site and GitHub must show them quickly.
$heavy = [Collections.Generic.List[string]]::new()
function Test-Weight([string] $Name, [long] $Most) {
    $file = Join-Path $images $Name
    if (-not (Test-Path $file)) {
        if (-not $Filter) { $heavy.Add("$Name was not made.") }
        return
    }
    $size = (Get-Item $file).Length
    '{0,-24}{1,12:N0} bytes' -f $Name, $size
    if ($size -gt $Most) { $heavy.Add("$Name is $size bytes, more than $Most.") }
}
foreach ($step in 'find', 'open', 'save', 'check', 'commit') {
    Test-Weight "$step-1x.webp" 110KB
    Test-Weight "$step-2x.webp" 260KB
    Test-Weight "$step-phone.webp" 200KB
}
Test-Weight 'film.gif' 3MB
Test-Weight 'film.mp4' 1.5MB
Test-Weight 'social.png' 500KB

$opening = @(Get-ChildItem (Join-Path $images 'opening') -File -ErrorAction SilentlyContinue)
$total = ($opening | Measure-Object Length -Sum).Sum
'{0,-24}{1,12:N0} bytes in {2} files' -f 'opening/', $total, $opening.Count
if ($total -gt 8MB) { $heavy.Add("opening/ is $total bytes, more than 8 MB.") }

if ($heavy.Count -gt 0) {
    throw ($heavy -join [Environment]::NewLine)
}

<#
.SYNOPSIS
Measures how quickly Nibbles and VS Code start, and how much memory each holds, on this computer, for the README.

.DESCRIPTION
Opens real windows of both programs, one at a time, so run it when nothing else is busy. Each program opens the same
plain text file in a folder named "demo", with a profile of its own (a scratch NIBBLES_HOME; for VS Code a scratch
--user-data-dir and --extensions-dir, so no extensions), so neither starts a language server and your own settings are
neither read nor changed.

For each program: one warm-up start, then -Runs measured starts. A start is timed until a window of the program shows
the folder's name in its title. Ten seconds later, memory is the private memory of every process the program started,
added up (shared memory is not counted, so a program of many processes is not counted twice over). The middle value of
the runs is printed, as a Markdown table with this computer's processor, memory and Windows build.

Only the processes this script starts are ended.

.PARAMETER Nibbles
The nibbles.exe to measure: an unpacked portable zip from artifacts/package.

.PARAMETER Code
VS Code's Code.exe.

.EXAMPLE
./scripts/measure.ps1 -Nibbles C:\temp\nibbles\nibbles.exe -Code "$env:LOCALAPPDATA\Programs\Microsoft VS Code\Code.exe"
#>
param(
    [Parameter(Mandatory)] [string] $Nibbles,
    [Parameter(Mandatory)] [string] $Code,
    [int] $Runs = 5
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$scratch = Join-Path ([System.IO.Path]::GetTempPath()) ("nibbles-measure-" + [guid]::NewGuid().ToString('N'))
$demo = Join-Path $scratch 'demo'
New-Item -ItemType Directory -Force $demo | Out-Null
$file = Join-Path $demo 'notes.txt'
Set-Content $file "Disk check notes`n- web01: /var/log at 10%, rotate logs`n- db01: data disk at 12%, ticket to grow it`n"

function Get-Tree([int] $root) {
    $all = Get-CimInstance Win32_Process | Select-Object ProcessId, ParentProcessId
    $ids = [System.Collections.Generic.List[int]]::new()
    $ids.Add($root)
    for ($i = 0; $i -lt $ids.Count; $i++) {
        foreach ($p in $all) {
            if ($p.ParentProcessId -eq $ids[$i] -and -not $ids.Contains([int]$p.ProcessId)) { $ids.Add([int]$p.ProcessId) }
        }
    }
    $ids
}

function Get-Middle([double[]] $values) {
    $sorted = @($values | Sort-Object)
    $sorted[[math]::Floor($sorted.Count / 2)]
}

function Measure-Program([string] $name, [scriptblock] $start, [string] $title) {
    $times = @(); $memory = @(); $count = 0
    for ($run = 0; $run -le $Runs; $run++) {
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $process = & $start
        $shown = $null
        $tree = @($process.Id)
        try {
            while ($watch.Elapsed.TotalSeconds -lt 60 -and $null -eq $shown) {
                foreach ($id in Get-Tree $process.Id) {
                    $running = Get-Process -Id $id -ErrorAction SilentlyContinue
                    if ($running -and $running.MainWindowTitle -match $title) { $shown = $watch.Elapsed.TotalMilliseconds }
                }
                Start-Sleep -Milliseconds 20
            }
            Start-Sleep -Seconds 10
            $tree = @(Get-Tree $process.Id)
            $bytes = ($tree | ForEach-Object { Get-Process -Id $_ -ErrorAction SilentlyContinue } | Measure-Object -Property PrivateMemorySize64 -Sum).Sum
        }
        finally {
            # Only what this run started is ended, a failed run's too.
            foreach ($id in (@(Get-Tree $process.Id) + $tree | Sort-Object -Unique -Descending)) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue }
            Start-Sleep -Seconds 2
        }
        if ($null -eq $shown) { throw "$name showed no window titled like '$title' within a minute." }
        if ($run -gt 0) { $times += $shown; $memory += $bytes; $count = $tree.Count }
    }
    [pscustomobject]@{ Name = $name; Start = (Get-Middle $times) / 1000; Memory = (Get-Middle $memory) / 1MB; Processes = $count }
}

try {
    $env:NIBBLES_HOME = Join-Path $scratch 'nibbles-home'
    New-Item -ItemType Directory -Force $env:NIBBLES_HOME | Out-Null
    # The build's commit follows a '+': the release is what a reader compares.
    $nibblesVersion = ((Get-Item $Nibbles).VersionInfo.ProductVersion -split '\+')[0]
    $n = Measure-Program "Nibbles $nibblesVersion" { Start-Process -FilePath $Nibbles -ArgumentList "`"$file`"" -PassThru } '^demo - Nibbles$'
    Remove-Item Env:NIBBLES_HOME

    $codeVersion = (Get-Item $Code).VersionInfo.ProductVersion
    $profileFolder = Join-Path $scratch 'code-profile'
    $extensions = Join-Path $scratch 'code-extensions'
    $c = Measure-Program "VS Code $codeVersion" {
        Start-Process -FilePath $Code -ArgumentList "--user-data-dir `"$profileFolder`" --extensions-dir `"$extensions`" --new-window `"$demo`" `"$file`"" -PassThru
    } 'notes\.txt - demo'

    $cpu = (Get-CimInstance Win32_Processor | Select-Object -First 1).Name.Trim()
    $ram = [math]::Round((Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1GB)
    $os = Get-CimInstance Win32_OperatingSystem
    "| | Start | Memory | Processes |"
    "|---|---|---|---|"
    foreach ($r in $n, $c) { "| {0} | {1:0.0} s | {2:N0} MB | {3} |" -f $r.Name, $r.Start, $r.Memory, $r.Processes }
    ""
    "Measured on $cpu, $ram GB, $($os.Caption) $($os.BuildNumber); the middle of $Runs starts after one warm-up."
}
finally {
    Remove-Item $scratch -Recurse -Force -ErrorAction SilentlyContinue
}

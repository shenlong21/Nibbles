# What the hooks share: reading their input, refusing a tool call, and asking Git where things are. Dot-sourced.

[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)

# The hook's input, or nothing when there is none or it is not JSON.
function Read-Hook {
    $reader = [IO.StreamReader]::new([Console]::OpenStandardInput(), [Text.UTF8Encoding]::new($false))
    try { $reader.ReadToEnd() | ConvertFrom-Json -ErrorAction Stop } catch { $null }
}

function Deny([string]$why) {
    @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = 'deny'; permissionDecisionReason = $why } } | ConvertTo-Json -Compress
    exit 0
}

# The Git folders of the work tree a folder is in: its own, the one all of them share, and its top. Nothing outside one.
function Get-Folders([string]$at) {
    if (-not $at -or -not (Test-Path -LiteralPath $at -PathType Container)) { return $null }
    $answer = @(git -C $at rev-parse --path-format=absolute --git-dir --git-common-dir --show-toplevel 2>$null)
    if ($LASTEXITCODE -ne 0 -or $answer.Count -ne 3) { return $null }
    [pscustomobject]@{ Own = $answer[0]; Common = $answer[1]; Top = $answer[2] }
}

# The main folder of this repository, asked of Git: a script may be a worktree's copy as well as the main folder's.
function Get-MainFolder {
    $folders = Get-Folders $PSScriptRoot
    if ($folders) { [IO.Path]::GetFullPath((Split-Path -Parent $folders.Common)) }
}

function Test-SamePath([string]$one, [string]$other) {
    $how = if ($IsWindows) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
    [string]::Equals([IO.Path]::GetFullPath($one), [IO.Path]::GetFullPath($other), $how)
}

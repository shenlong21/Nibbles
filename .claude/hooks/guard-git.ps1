# PreToolUse on Bash: the owner pushes; work is on a branch; hooks are not skipped (docs/working-agreement.md).

$hook = [Console]::In.ReadToEnd() | ConvertFrom-Json -ErrorAction SilentlyContinue
$command = [string]$hook.tool_input.command
if (-not $command) { exit 0 }

function Deny([string]$why) {
    @{ hookSpecificOutput = @{ hookEventName = 'PreToolUse'; permissionDecision = 'deny'; permissionDecisionReason = $why } } | ConvertTo-Json -Compress
    exit 0
}

if ($command -match '\bgit\b[^|;&]*\bpush\b') {
    Deny 'The owner pushes: give them the command in its own code block (docs/working-agreement.md).'
}
if ($command -match '--no-verify') {
    Deny 'Hooks are not skipped: fix what the hook found.'
}
if ($command -match '\bgit\b[^|;&]*\bcommit\b') {
    $root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
    $branch = (git -C $root branch --show-current 2>$null)
    if ($branch -in 'main', 'master') {
        Deny "This would commit on $branch. Switch to a branch first (git switch -c <name>), in its own call."
    }
}
exit 0

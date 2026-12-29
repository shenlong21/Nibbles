# Stop: a turn does not end while the session's feature says its work is done but an item is open or ticked without
# evidence; while it is being built, the answer is made to name its open items. Blocks once: a second stop goes through.
# The session's feature is the ledger of the branch of the worktree it is in, read there: in the main folder, outside the
# repository and for a subagent nothing is held.

. (Join-Path $PSScriptRoot 'Hook.ps1')
. (Join-Path $PSScriptRoot 'Ledgers.ps1')

$hook = Read-Hook
if (-not $hook -or $hook.stop_hook_active -or $hook.agent_id) { exit 0 }

$here = Get-Folders ([string]$hook.cwd)
$ours = Get-Folders $PSScriptRoot
if (-not $here -or -not $ours -or -not (Test-SamePath $here.Common $ours.Common) -or (Test-SamePath $here.Own $here.Common)) { exit 0 }
$branch = [string](git -C $here.Top branch --show-current 2>$null)
if (-not $branch) { exit 0 }

$said = @()
foreach ($ledger in Get-Ledgers $here.Top | Where-Object { $_.Branch -ceq $branch }) {
    if ($ledger.NoEvidence.Count -gt 0) {
        $said += "$($ledger.Path): ticked without evidence (add '— evidence: ...' or untick): $($ledger.NoEvidence -join '; ')"
    }
    if ($ledger.Open.Count -gt 0) {
        switch ($ledger.Status) {
            { $_ -in 'review', 'done' } { $said += "$($ledger.Path) is '$($ledger.Status)' with open items: $($ledger.Open -join '; '). Finish them, drop them with the owner's word, or set the status back." }
            'building' { $said += "$($ledger.Path) is being built; say in your answer which of its items are still open: $($ledger.Open -join '; ')" }
        }
    }
}

if ($said.Count -gt 0) {
    @{ decision = 'block'; reason = ($said -join "`n") } | ConvertTo-Json -Compress
}
exit 0

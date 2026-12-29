# UserPromptSubmit: names the features not yet done, so that an ask in this message goes into its ledger. The names are the
# main folder's; one being built or reviewed is read from the worktree of its branch, where its live copy is. Says nothing
# when there are none.

. (Join-Path $PSScriptRoot 'Hook.ps1')
. (Join-Path $PSScriptRoot 'Ledgers.ps1')

$hook = Read-Hook
$main = Get-MainFolder
if (-not $main) { exit 0 }
$open = @(Get-Ledgers $main | Where-Object { $_.Status -ne 'done' })
if ($open.Count -eq 0) { exit 0 }

$trees = [Collections.Generic.Dictionary[string, string]]::new([StringComparer]::Ordinal)
$tree = $null
foreach ($line in git -C $main worktree list --porcelain) {
    if ($line -match '^worktree (.+)$') { $tree = $Matches[1] }
    elseif ($line -match '^branch refs/heads/(.+)$') { $trees[$Matches[1]] = $tree }
}
$here = Get-Folders ([string]$hook.cwd)

$names = foreach ($ledger in $open) {
    $at = if ($ledger.Branch -and $trees.ContainsKey($ledger.Branch)) { $trees[$ledger.Branch] }
    if ($at -and (Test-SamePath $at $main)) { $at = $null }
    $live = $ledger
    $where = ''
    if ($at -and $ledger.Status -in 'building', 'review') {
        $there = Get-Ledgers $at | Where-Object { $_.Path -ceq $ledger.Path }
        if ($there) {
            $live = $there
            $where = ", live in $([IO.Path]::GetRelativePath($main, $at).Replace('\', '/'))"
        }
    }
    $mine = if ($at -and $here -and (Test-SamePath $at $here.Top)) { " — this session's" } else { '' }
    "$($live.Path) ($($live.Status), $($live.Open.Count) open$where)$mine"
}
"Open features: $($names -join ', '). If this message adds or changes an ask of one, add it under its Asks before working; a new feature or fix gets its own ledger (docs/features/README.md)."
exit 0

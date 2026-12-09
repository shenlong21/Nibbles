# Stop: a turn does not end while a ledger says the work is done but an item is open or ticked without evidence; while a
# feature is being built, the answer is made to name its open items. Blocks once: a second stop goes through.

$hook = [Console]::In.ReadToEnd() | ConvertFrom-Json -ErrorAction SilentlyContinue
if ($hook.stop_hook_active) { exit 0 }

. (Join-Path $PSScriptRoot 'Ledgers.ps1')

$said = @()
foreach ($ledger in Get-Ledgers) {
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

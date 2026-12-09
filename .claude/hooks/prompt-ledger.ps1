# UserPromptSubmit: names the features not yet done, so that an ask in this message goes into its ledger. Says nothing when
# there are none.

. (Join-Path $PSScriptRoot 'Ledgers.ps1')

$open = @(Get-Ledgers | Where-Object { $_.Status -ne 'done' })
if ($open.Count -gt 0) {
    $names = ($open | ForEach-Object { "$($_.Path) ($($_.Status), $($_.Open.Count) open)" }) -join ', '
    "Open features: $names. If this message adds or changes an ask of one, add it under its Asks before working; a new feature or fix gets its own ledger (docs/features/README.md)."
}
exit 0

# Reads the feature ledgers (docs/features/<date>-<slug>.md) for the hooks. Dot-sourced.

$Root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

function Get-Ledgers {
    $folder = Join-Path $Root 'docs/features'
    if (-not (Test-Path $folder)) { return @() }
    Get-ChildItem $folder -Filter '*.md' | Where-Object { $_.Name -match '^\d{4}-\d{2}-\d{2}-' } | ForEach-Object {
        $lines = Get-Content $_.FullName
        $status = ($lines | Where-Object { $_ -match '^status:\s*(\S+)' } | Select-Object -First 1) -replace '^status:\s*', ''
        $items = $lines | Where-Object { $_ -match '^\s*- \[[ xX]\] (~~)?R\d+' }
        [pscustomobject]@{
            Path       = "docs/features/$($_.Name)"
            Status     = $status.Trim()
            Open       = @($items | Where-Object { $_ -match '^\s*- \[ \]' } | ForEach-Object { ($_ -replace '^\s*- \[ \]\s*', '').Trim() })
            NoEvidence = @($items | Where-Object { $_ -match '^\s*- \[[xX]\]' -and $_ -notmatch '(evidence|dropped):' } | ForEach-Object { ($_ -replace '^\s*- \[[xX]\]\s*', '').Trim() })
        }
    }
}

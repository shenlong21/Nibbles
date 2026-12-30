# Reads the feature ledgers (docs/features/<date>-<slug>.md) of one work tree for the hooks. Dot-sourced.

function Get-Ledgers([string]$root) {
    $folder = Join-Path $root 'docs/features'
    if (-not (Test-Path -LiteralPath $folder)) { return @() }
    Get-ChildItem -LiteralPath $folder -Filter '*.md' | Where-Object { $_.Name -match '^\d{4}-\d{2}-\d{2}-' } | ForEach-Object {
        $lines = Get-Content -LiteralPath $_.FullName
        $status = ($lines | Where-Object { $_ -match '^status:\s*(\S+)' } | Select-Object -First 1) -replace '^status:\s*', ''
        $branch = [string]($lines | Where-Object { $_ -match '^branch:' } | Select-Object -First 1) -replace '^branch:\s*`?([^\s`]*).*$', '$1'
        $items = $lines | Where-Object { $_ -match '^\s*- \[[ xX]\] (~~)?R\d+' }
        [pscustomobject]@{
            Path       = "docs/features/$($_.Name)"
            Status     = $status.Trim()
            Branch     = $branch
            Open       = @($items | Where-Object { $_ -match '^\s*- \[ \]' } | ForEach-Object { ($_ -replace '^\s*- \[ \]\s*', '').Trim() })
            NoEvidence = @($items | Where-Object { $_ -match '^\s*- \[[xX]\]' -and $_ -notmatch '(evidence|dropped):' } | ForEach-Object { ($_ -replace '^\s*- \[[xX]\]\s*', '').Trim() })
        }
    }
}

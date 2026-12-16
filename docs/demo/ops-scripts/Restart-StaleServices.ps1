<#
.SYNOPSIS
Lists the services in config.yaml that have been running longer than allowed, and says what would be restarted.

.DESCRIPTION
A made-up script for Nibbles' pictures. It restarts nothing: with -WhatIf (the default here) it only prints its plan.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [string] $Config = (Join-Path $PSScriptRoot 'config.yaml'),
    [int] $MaxDays = 30
)

# A tiny reader for the one list config.yaml holds; a real script would use powershell-yaml.
function Read-Services {
    param([string] $Path)
    $current = $null
    foreach ($line in Get-Content $Path) {
        if ($line -match '^\s*-\s*name:\s*(.+)$') {
            if ($current) { [pscustomobject]$current }
            $current = @{ Name = $Matches[1].Trim(); UptimeDays = 0; Host = '' }
        } elseif ($current -and $line -match '^\s*uptimeDays:\s*(\d+)') {
            $current.UptimeDays = [int]$Matches[1]
        } elseif ($current -and $line -match '^\s*host:\s*(.+)$') {
            $current.Host = $Matches[1].Trim()
        }
    }
    if ($current) { [pscustomobject]$current }
}

Write-Host "Services running longer than $MaxDays days:" -ForegroundColor Cyan
$stale = Read-Services $Config | Where-Object UptimeDays -gt $MaxDays

foreach ($service in $stale) {
    if ($PSCmdlet.ShouldProcess("$($service.Name) on $($service.Host)", 'Restart')) {
        Write-Host "  restarting $($service.Name) on $($service.Host)" -ForegroundColor Yellow
    }
}
Write-Host ("{0} of them." -f @($stale).Count) -ForegroundColor Green

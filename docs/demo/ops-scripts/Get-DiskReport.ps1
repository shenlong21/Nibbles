<#
.SYNOPSIS
Reports free disk space on the servers in servers.json and warns about the ones running low.

.DESCRIPTION
A made-up script for Nibbles' pictures: it reads its numbers from servers.json in this folder and touches no real
server, so it runs anywhere.
#>
[CmdletBinding()]
param(
    # Below this share of free space a disk is reported as low.
    [ValidateRange(1, 99)]
    [int] $WarnPercent = 15,

    [string] $Inventory = (Join-Path $PSScriptRoot 'servers.json')
)

function Get-FreePercent {
    param([double] $FreeGB, [double] $SizeGB)
    if ($SizeGB -le 0) { return 0 }
    [math]::Round(100 * $FreeGB / $SizeGB, 1)
}

function Write-Status {
    param([string] $Text, [ConsoleColor] $Colour = 'Gray')
    Write-Host ("[{0:HH:mm:ss}] {1}" -f (Get-Date), $Text) -ForegroundColor $Colour
}

Write-Status "Reading inventory from $(Split-Path $Inventory -Leaf)" Cyan
$servers = Get-Content $Inventory -Raw | ConvertFrom-Json

$report = foreach ($server in $servers.servers) {
    Write-Status "Checking $($server.name) ($($server.role))"
    foreach ($disk in $server.disks) {
        $free = Get-FreePercent -FreeGB $disk.freeGB -SizeGB $disk.sizeGB
        [pscustomobject]@{
            Server = $server.name
            Disk   = $disk.mount
            SizeGB = $disk.sizeGB
            FreeGB = $disk.freeGB
            'Free%' = $free
            State  = if ($free -lt $WarnPercent) { 'LOW' } else { 'ok' }
        }
    }
}

$report | Sort-Object 'Free%' | Format-Table -AutoSize | Out-String | Write-Host

$low = @($report | Where-Object State -eq 'LOW')
if ($low.Count -gt 0) {
    foreach ($disk in $low) {
        Write-Status "Low on space: $($disk.Server) $($disk.Disk) has $($disk.'Free%')% free" Yellow
    }
}
Write-Status ("Done: {0} disks on {1} servers, {2} low." -f $report.Count, @($servers.servers).Count, $low.Count) Green

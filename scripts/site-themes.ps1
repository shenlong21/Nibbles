<#
.SYNOPSIS
Writes site/themes.css, the site's colours, from the app's own palettes. Run it after a palette changes.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$env:NIBBLES_SITE_THEMES = 'write'
try {
    dotnet test (Join-Path $root 'tests/Nibbles.Tests') -c Release --filter 'FullyQualifiedName~SiteRulesTests'
    if ($LASTEXITCODE -ne 0) { throw "The site's rule tests failed ($LASTEXITCODE)." }
}
finally {
    Remove-Item Env:NIBBLES_SITE_THEMES -ErrorAction SilentlyContinue
}

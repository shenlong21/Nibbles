<#
.SYNOPSIS
Raises the version of one language server Nibbles installs: writes its version, and the checksum or lock file that goes
with it. Read the diff before committing it.

.DESCRIPTION
For powershell: downloads that release's PowerShellEditorServices.zip, computes its SHA-256, compares it with the one
GitHub shows for the file, and writes both constants in src/Nibbles.Core/Lsp/ServerVersions.cs.

For bash, yaml and json: writes the version into src/Nibbles.Core/Lsp/Npm/<server>/package.json and has npm make
package-lock.json again. Nothing is installed (--package-lock-only) and no package's script is run.

Afterwards run the tests of the locks, and the one that installs all four for real:
  dotnet test tests/Nibbles.UnitTests --filter FullyQualifiedName~ServerInstall
  $env:NIBBLES_NETWORK = 1; dotnet test tests/Nibbles.UnitTests --filter FullyQualifiedName~ServerNetwork

.EXAMPLE
./scripts/server-versions.ps1 yaml 2.0.0
#>
param(
    [Parameter(Mandatory)] [ValidateSet('powershell', 'bash', 'yaml', 'json')] [string] $Server,
    [Parameter(Mandatory)] [ValidatePattern('^\d+\.\d+\.\d+$')] [string] $Version
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$lsp = Join-Path $PSScriptRoot '../src/Nibbles.Core/Lsp' | Resolve-Path
$scratch = Join-Path ([System.IO.Path]::GetTempPath()) ('nibbles-versions-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $scratch | Out-Null
try {
    if ($Server -eq 'powershell') {
        $asset = 'PowerShellEditorServices.zip'
        $release = Invoke-RestMethod "https://api.github.com/repos/PowerShell/PowerShellEditorServices/releases/tags/v$Version"
        $shown = @($release.assets | Where-Object name -EQ $asset)
        if ($shown.Count -ne 1) { throw "Release v$Version has no $asset." }
        $zip = Join-Path $scratch $asset
        Invoke-WebRequest $shown[0].browser_download_url -OutFile $zip
        $hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        if ($shown[0].digest -ne "sha256:$hash") { throw "The download's SHA-256 is $hash, and GitHub shows $($shown[0].digest). Nothing was written." }
        $file = Join-Path $lsp 'ServerVersions.cs'
        $text = [System.IO.File]::ReadAllText($file)
        $text = $text -replace '(const string PowerShell = ")[^"]*', "`${1}$Version"
        $text = $text -replace '(const string PowerShellSha256 = ")[^"]*', "`${1}$hash"
        [System.IO.File]::WriteAllText($file, $text)
        Write-Host "PowerShell Editor Services $Version, $((Get-Item $zip).Length) bytes, SHA-256 $hash"
    }
    else {
        $package = @{ bash = 'bash-language-server'; yaml = 'yaml-language-server'; json = 'vscode-langservers-extracted' }[$Server]
        $folder = Join-Path $lsp "Npm/$Server"
        $manifest = [System.IO.File]::ReadAllText((Join-Path $folder 'package.json'))
        $manifest = $manifest -replace "(`"$package`": `")[^`"]*", "`${1}$Version"
        [System.IO.File]::WriteAllText((Join-Path $scratch 'package.json'), $manifest)
        Push-Location $scratch
        try {
            npm install --package-lock-only --ignore-scripts --no-audit --no-fund
            if ($LASTEXITCODE -ne 0) { throw "npm ended with $LASTEXITCODE. Nothing was written." }
        }
        finally { Pop-Location }
        Copy-Item (Join-Path $scratch 'package.json'), (Join-Path $scratch 'package-lock.json') $folder
        Write-Host "$package $Version is locked in $folder"
    }
}
finally {
    Remove-Item -Recurse -Force $scratch -ErrorAction SilentlyContinue
}

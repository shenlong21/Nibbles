# PreToolUse on Edit, Write and NotebookEdit: code and tests are not changed in the main folder (docs/features/README.md).
# The commit would be refused (.githooks/pre-commit); this stops the change before another session is surprised by it.

. (Join-Path $PSScriptRoot 'Hook.ps1')

$hook = Read-Hook
$file = [string]$hook.tool_input.file_path
if (-not $file) { $file = [string]$hook.tool_input.notebook_path }
if (-not $file) { exit 0 }

$main = Get-MainFolder
if (-not $main) { exit 0 }
$base = if ($hook.cwd) { [string]$hook.cwd } else { $main }
$full = [IO.Path]::GetFullPath($file, $base)

$how = if ($IsWindows) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
$inside = $main.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
if (-not $full.StartsWith($inside, $how)) { exit 0 }
$path = $full.Substring($inside.Length).Replace('\', '/')

if ($path.StartsWith('.claude/worktrees/', $how)) { exit 0 }
if ($path -match '\.md$' -and $path -notmatch '^(\.claude|src|site)/') { exit 0 }
git -C $main check-ignore -q -- $path 2>$null
if ($LASTEXITCODE -eq 0) { exit 0 }

Deny "Only documents are changed in the main folder, and '$path' is not one. Make the change in the feature's worktree (git worktree add .claude/worktrees/<slug> -b <branch> main, then EnterWorktree with that path)."

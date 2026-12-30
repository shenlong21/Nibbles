# PreToolUse on Bash and PowerShell: the owner pushes, hooks are not skipped or unset, nothing unfinished is thrown away
# (docs/working-agreement.md, docs/features/README.md). What may be committed where is Git's own hook's (.githooks).
#
# The command is read as a shell reads it, far enough to tell a command from a text: the body of a here-document or
# here-string, a comment and a quoted string with a space in it are only text. A text is read as commands too where it
# could run: a shell or interpreter is named, or it can hold a substitution. In doubt it refuses.

. (Join-Path $PSScriptRoot 'Hook.ps1')

$hook = Read-Hook
$command = [string]$hook.tool_input.command
if ($command -notmatch 'git') { exit 0 }

$powerShell = $hook.tool_name -eq 'PowerShell'
$escape = if ($powerShell) { '`' } else { '\' }
$mark = [string][char]1
$interpreters = 'bash', 'sh', 'zsh', 'dash', 'pwsh', 'powershell', 'cmd', 'wsl', 'python', 'python3', 'py', 'eval', 'iex', 'invoke-expression', 'xargs', 'ssh'
$inDoubt = 'If the words are only text, put the text in a file and pass the file.'

function Get-Name([string]$word) { (($word -split '[\\/]')[-1]) -replace '\.exe$', '' }

# Where the quote that closes the one before $i is, or -1. A substitution in double quotes may hold quotes of its own.
function Find-Quote([string]$s, [int]$i, [string]$quote) {
    while ($i -lt $s.Length) {
        $c = [string]$s[$i]
        if ($quote -eq '"' -and $c -eq $escape) { $i += 2; continue }
        if ($quote -eq '"' -and $c -eq '$' -and $i + 1 -lt $s.Length -and $s[$i + 1] -eq '(') {
            $i = (Read-Code $s ($i + 2) ')' $null).End
            continue
        }
        if ($c -eq $quote) {
            if ($powerShell -and $i + 1 -lt $s.Length -and [string]$s[$i + 1] -eq $quote) { $i += 2; continue }
            return $i
        }
        $i++
    }
    -1
}

# Reads commands from $i to the end, or to the ')' that closes a substitution. Each command is a list of words; each text
# found is kept beside them in $found, to be judged once it is known whether an interpreter is named.
function Read-Code([string]$s, [int]$i, [string]$closer, $found) {
    if ($null -eq $found) { $found = [pscustomobject]@{ Commands = [Collections.Generic.List[object]]::new(); Texts = [Collections.Generic.List[object]]::new() } }
    $state = @{ Words = [Collections.Generic.List[string]]::new(); Word = [Text.StringBuilder]::new(); Has = $false; Drop = $false }
    $heredocs = [Collections.Generic.List[object]]::new()
    $depth = 0

    function Add-Piece([string]$piece) { [void]$state.Word.Append($piece); $state.Has = $true }
    function Close-Word {
        if ($state.Has) {
            if ($state.Drop) { $state.Drop = $false } else { $state.Words.Add($state.Word.ToString()) }
        }
        [void]$state.Word.Clear(); $state.Has = $false
    }
    function Close-Command {
        Close-Word
        if ($state.Words.Count -gt 0) { $found.Commands.Add($state.Words.ToArray()) }
        $state.Words.Clear(); $state.Drop = $false
    }
    function Add-Quoted([string]$content, [bool]$substitutes) {
        # A quoted path to git.exe or to an interpreter is that program.
        if ($content -match '^([^\r\n]*[\\/])?git(\.exe)?$') { Add-Piece 'git'; return }
        if ($content -match '^[^\r\n]*[\\/]([\w-]+)(\.exe)?$' -and $Matches[1] -in $interpreters) { Add-Piece $Matches[1]; return }
        if ($content -match '\s') { Add-Piece $mark } else { Add-Piece $content }
        if ($substitutes -or $content -match '\s') { $found.Texts.Add([pscustomobject]@{ Content = $content; Substitutes = $substitutes }) }
    }

    while ($i -lt $s.Length) {
        $c = [string]$s[$i]
        $next = if ($i + 1 -lt $s.Length) { [string]$s[$i + 1] } else { '' }

        if ($c -eq $closer -and $depth -eq 0) { Close-Command; return [pscustomobject]@{ End = $i + 1; Found = $found } }

        if ($c -eq ' ' -or $c -eq "`t" -or $c -eq "`r") { Close-Word; $i++; continue }

        if ($c -eq "`n") {
            Close-Command
            $i++
            foreach ($doc in $heredocs) {
                $body = $i
                $closed = $false
                while ($i -lt $s.Length) {
                    $end = $s.IndexOf("`n", $i)
                    if ($end -lt 0) { $end = $s.Length }
                    $line = $s.Substring($i, $end - $i).TrimEnd("`r")
                    $check = if ($doc.Tabs) { $line.TrimStart("`t") } else { $line }
                    $inside = $closer -eq ')' -and $check.StartsWith("$($doc.Word))", [StringComparison]::Ordinal)
                    if ($check -ceq $doc.Word -or $inside) {
                        $text = $s.Substring($body, $i - $body)
                        $i = if ($inside) { $i + $line.Length - $check.Length + $doc.Word.Length } else { [Math]::Min($end + 1, $s.Length) }
                        $closed = $true
                        break
                    }
                    $i = $end + 1
                }
                # A body with no end is in doubt: it is read as commands.
                if (-not $closed) { $i = [Math]::Min($i, $s.Length); $text = $s.Substring($body) }
                $found.Texts.Add([pscustomobject]@{ Content = $text; Substitutes = (-not $closed) -or ((-not $doc.Literal) -and $text -match '\$\(|`') })
            }
            $heredocs.Clear()
            continue
        }

        if ($powerShell -and $c -eq '<' -and $next -eq '#') {
            $end = $s.IndexOf('#>', $i + 2)
            if ($end -ge 0) { $i = $end + 2; continue }
        }

        if ($c -eq '#' -and -not $state.Has) {
            $end = $s.IndexOf("`n", $i)
            $i = if ($end -lt 0) { $s.Length } else { $end }
            continue
        }

        if ($c -eq $escape) {
            if ($next -eq "`r" -and $i + 2 -lt $s.Length -and $s[$i + 2] -eq "`n") { $i += 3; continue }
            if ($next -ne "`n") { Add-Piece $next }
            $i += 2
            continue
        }

        # A here-string of PowerShell: @' or @", its lines, and '@ or "@ at the start of one.
        if ($c -eq '@' -and ($next -eq "'" -or $next -eq '"')) {
            $start = $s.IndexOf("`n", $i + 2)
            if ($start -ge 0 -and $s.Substring($i + 2, $start - $i - 2).Trim() -eq '') {
                $end = $s.IndexOf("`n$next@", $start)
                if ($end -ge 0) {
                    $content = $s.Substring($start + 1, [Math]::Max(0, $end - $start - 1))
                    Add-Piece $mark
                    $found.Texts.Add([pscustomobject]@{ Content = $content; Substitutes = $next -eq '"' -and $content -match '\$\(|`' })
                    $i = $end + 3
                    continue
                }
            }
        }

        if ($c -eq "'" -or $c -eq '"') {
            $end = Find-Quote $s ($i + 1) $c
            if ($end -lt 0) { Add-Piece $c; $i++; continue }
            $content = $s.Substring($i + 1, $end - $i - 1)
            Add-Quoted $content ($c -eq '"' -and $content -match '\$\(|`')
            $i = $end + 1
            continue
        }

        if ($c -eq '$' -and $next -eq "'" -and -not $powerShell) {
            $end = $i + 2
            while ($end -lt $s.Length -and $s[$end] -ne "'") { $end += if ($s[$end] -eq '\') { 2 } else { 1 } }
            if ($end -lt $s.Length) {
                Add-Quoted $s.Substring($i + 2, $end - $i - 2) $false
                $i = $end + 1
                continue
            }
        }

        if ($c -eq '$' -and $next -eq '(') {
            Add-Piece $mark
            $i = (Read-Code $s ($i + 2) ')' $found).End
            continue
        }

        # The backticks of Bash substitute a command.
        if ($c -eq '`') {
            $end = $i + 1
            while ($end -lt $s.Length -and $s[$end] -ne '`') { $end += if ($s[$end] -eq '\') { 2 } else { 1 } }
            if ($end -lt $s.Length) {
                Add-Piece $mark
                $found.Texts.Add([pscustomobject]@{ Content = $s.Substring($i + 1, $end - $i - 1); Substitutes = $true })
                $i = $end + 1
                continue
            }
        }

        if ($c -eq '<' -and $next -eq '<' -and -not $powerShell) {
            if ($i + 2 -lt $s.Length -and $s[$i + 2] -eq '<') { Close-Word; $i += 3; continue }
            $open = [regex]::new('\G<<(-?)[ \t]*(\\?)([''"]?)([^\s''"<>;|&()\\]+)\3').Match($s, $i)
            if ($open.Success) {
                Close-Word
                $heredocs.Add([pscustomobject]@{ Word = $open.Groups[4].Value; Tabs = $open.Groups[1].Value -eq '-'; Literal = ($open.Groups[2].Value + $open.Groups[3].Value) -ne '' })
                $i += $open.Length
                continue
            }
        }

        # A redirection and what it goes to are no words of the command.
        if ($c -eq '>' -or $c -eq '<' -or ($c -eq '&' -and $next -eq '>')) {
            if ($state.Word.ToString() -match '^(\d+|\*)$') { [void]$state.Word.Clear(); $state.Has = $false }
            Close-Word
            while ($i -lt $s.Length -and '<>&|'.Contains($s[$i])) { $i++ }
            $state.Drop = $true
            continue
        }

        # ${x} and HEAD@{1} are parts of a word; a brace by itself starts a block.
        if ($c -eq '{' -and $state.Has) {
            $end = $s.IndexOf('}', $i)
            if ($end -ge 0) { Add-Piece $s.Substring($i, $end - $i + 1); $i = $end + 1; continue }
        }

        if (';|&(){}'.Contains($c)) {
            Close-Command
            if ($c -eq '(') { $depth++ } elseif ($c -eq ')' -and $depth -gt 0) { $depth-- }
            $i++
            continue
        }

        Add-Piece $c
        $i++
    }
    Close-Command
    [pscustomobject]@{ End = $s.Length; Found = $found }
}

# The commands of a text, and of every text in it that could run.
function Get-Commands([string]$s, [bool]$interpreted, [int]$level) {
    if ($level -gt 6) { Deny "The command is nested too deeply to be read. $inDoubt" }
    $found = (Read-Code $s 0 '' $null).Found
    foreach ($words in $found.Commands) {
        if ($words | Where-Object { (Get-Name $_) -in $interpreters }) { $interpreted = $true }
    }
    foreach ($words in $found.Commands) { , $words }
    foreach ($text in $found.Texts) {
        if ($interpreted -or $text.Substitutes) { Get-Commands $text.Content $interpreted ($level + 1) }
    }
}

$script:hooksSet = $null
function Test-HooksSet {
    if ($null -eq $script:hooksSet) {
        $main = Get-MainFolder
        $path = if ($main) { [string](git -C $main config --get core.hooksPath) }
        $script:hooksSet = $path.TrimEnd('/', '\') -ceq '.githooks'
    }
    $script:hooksSet
}

function Judge-Commit([string[]]$rest) {
    for ($k = 0; $k -lt $rest.Count; $k++) {
        $word = $rest[$k]
        if ($word -ceq '--') { break }
        if ($word -cin '--message', '--file', '--reuse-message', '--reedit-message', '--template', '--author', '--date') { $k++; continue }
        if ($word -cmatch '^-[a-zA-Z]') {
            foreach ($letter in $word.Substring(1).ToCharArray()) {
                if ($letter -ceq 'n') { Deny "Hooks are not skipped (-n is --no-verify): fix what the hook found. $inDoubt" }
                if ('mFCct'.IndexOf($letter) -ge 0) { if ($word.EndsWith($letter)) { $k++ }; break }
                if ('Su'.IndexOf($letter) -ge 0) { break }
            }
        }
    }
    if (-not (Test-HooksSet)) {
        Deny 'Commits wait until the hook that judges them is set: the owner runs, once, in the main folder: git config core.hooksPath .githooks'
    }
}

function Judge-Config([string[]]$rest) {
    $plain = @($rest | Where-Object { $_ -notmatch '^-' })
    if ($rest | Where-Object { $_ -cin '-e', '--edit' }) { Deny "The Git configuration is not edited by hand here: it holds core.hooksPath. $inDoubt" }
    if ($plain.Count -gt 0 -and $plain[0] -ceq 'edit') { Deny "The Git configuration is not edited by hand here: it holds core.hooksPath. $inDoubt" }
    if (($rest | Where-Object { $_ -match '^(--)?(remove|rename)-section$' }) -and ($rest -contains 'core')) { Deny 'The core section holds core.hooksPath: it is left as it is.' }
    $key = @($plain | Where-Object { $_ -match '^core\.hookspath' })
    if ($key.Count -eq 0) { return }
    $reads = [bool]($rest | Where-Object { $_ -cmatch '^--get(-all|-regexp)?$' }) -or ($plain[0] -ceq 'get')
    $writes = [bool]($rest | Where-Object { $_ -cmatch '^--(unset|unset-all|add|replace-all)$' }) -or ($plain[0] -cin 'set', 'unset')
    if (-not $reads -and ($writes -or $plain[-1] -notmatch '^core\.hookspath$')) {
        Deny 'core.hooksPath is set by the owner alone: it is what has commits judged.'
    }
}

function Judge-Git([string[]]$words) {
    $k = 0
    while ($k -lt $words.Count -and $words[$k].StartsWith('-')) {
        $option = $words[$k]
        $value = if ($k + 1 -lt $words.Count) { $words[$k + 1] } else { '' }
        if ($option -cin '-c', '--config-env') {
            if ($value -match '^core\.hookspath(=|$)') { Deny 'core.hooksPath is set by the owner alone: it is what has commits judged.' }
            $k += 2
            continue
        }
        if ($option -match '^--config-env=core\.hookspath=') { Deny 'core.hooksPath is set by the owner alone: it is what has commits judged.' }
        $k += if ($option -cin '-C', '--git-dir', '--work-tree', '--namespace') { 2 } else { 1 }
    }
    if ($k -ge $words.Count) { return }
    $sub = $words[$k]
    $rest = [string[]]@($words | Select-Object -Skip ($k + 1))

    if ($sub -in 'push', 'send-pack' -or ($sub -in 'subtree', 'lfs' -and $rest -contains 'push')) {
        Deny "The owner pushes: give them the command in its own code block (docs/working-agreement.md). $inDoubt"
    }
    if ($rest | Where-Object { $_ -cmatch '^--no-veri' }) { Deny "Hooks are not skipped: fix what the hook found. $inDoubt" }
    switch ($sub) {
        'commit' { Judge-Commit $rest }
        'config' { Judge-Config $rest }
        'worktree' {
            if ($rest -contains 'remove' -and ($rest | Where-Object { $_ -cmatch '^(-[a-z]*f[a-z]*|--f(o(r(ce?)?)?)?)$' })) {
                Deny 'A worktree is removed without force: Git refuses while something in it is not committed. Leave it, and tell the owner why.'
            }
        }
        'branch' {
            $delete = [bool]($rest | Where-Object { $_ -cmatch '^(-[a-zA-Z]*d[a-zA-Z]*|--delete)$' })
            $force = [bool]($rest | Where-Object { $_ -cmatch '^(-[a-zA-Z]*f[a-zA-Z]*|--force)$' })
            if (($rest | Where-Object { $_ -cmatch '^-[a-zA-Z]*D[a-zA-Z]*$' }) -or ($delete -and $force)) {
                Deny 'A branch is deleted without force (git branch -d): Git refuses while a commit of it is not merged. Leave it, and tell the owner why.'
            }
        }
    }
}

try {
    $commands = @(Get-Commands $command $false 0)
    $environment = $false
    $hooksPath = $false
    foreach ($words in $commands) {
        foreach ($word in $words) {
            if ($word -match 'GIT_CONFIG') { $environment = $true }
            if ($word -match 'core\.hookspath') { $hooksPath = $true }
        }
        for ($n = 0; $n -lt $words.Count; $n++) {
            if ((Get-Name $words[$n]) -eq 'git') { Judge-Git ([string[]]@($words | Select-Object -Skip ($n + 1))) }
        }
    }
    if ($environment -and $hooksPath) { Deny 'core.hooksPath is set by the owner alone, by no variable either.' }
}
catch {
    Deny "The command could not be read ($($_.Exception.Message)). $inDoubt"
}
exit 0

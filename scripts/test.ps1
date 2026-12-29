<#
.SYNOPSIS
Runs the whole test suite in parts at once, and ends with one list of what is wrong.

.DESCRIPTION
Builds once, lists the tests of both test projects and deals whole classes into parts: the unit tests are one, and the
classes of Nibbles.Tests go into nine more, the largest first into the part with the fewest tests. No more than four run
at once, and the next starts as soon as one ends, so that a slow part does not decide the run: first the unit tests, then
the parts with the most window tests, which are the slow ones.
On Linux the tests that start servers (Window.Server*, RealServerTests, SudoServerTests) are a part of their own, run
after the others, because together they have hung the test host (tests/FLAKES.md).

Each part has artifacts/tests/<part> for its log, results and pictures; the pictures are gathered into
artifacts/bin/Nibbles.Tests/<configuration>/shots at the end. A test silent for -HangLimit ends its part, and a part
over -PartMinutes is ended with the processes it started. Nothing else is ended.

Every listed test must have its result in exactly one part. The script fails, with exit code 1, for a failed test, a
test that did not run or ran in two parts, and a part that crashed or hung. Skipped tests are listed and do not fail it.

Only one run at a time in a checkout: a second one says so and ends.

.PARAMETER Configuration
Debug, or Release (when a copy of the app is running, which locks the Debug build).

.PARAMETER HangLimit
How long a test may be silent, as dotnet test's --blame-hang-timeout takes it.

.PARAMETER PartMinutes
How long a part may take.

.PARAMETER Deal
No run: prints the parts for the tests in a listing (the output of dotnet test --list-tests, of both projects).

.PARAMETER Check
No run: judges the results already in a folder laid out as artifacts/tests is (list.txt, and a folder a part).

.PARAMETER Linux
Deals as on Linux. It is this computer's system unless said.

.EXAMPLE
./scripts/test.ps1
#>
[CmdletBinding(DefaultParameterSetName = 'Run')]
param(
    [Parameter(ParameterSetName = 'Run')] [ValidateSet('Debug', 'Release')] [string] $Configuration = 'Debug',
    [Parameter(ParameterSetName = 'Run')] [string] $HangLimit = '5m',
    [Parameter(ParameterSetName = 'Run')] [int] $PartMinutes = 20,
    [Parameter(ParameterSetName = 'Deal', Mandatory)] [string] $Deal,
    [Parameter(ParameterSetName = 'Check', Mandatory)] [string] $Check,
    [switch] $Linux = $IsLinux
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$root = Split-Path $PSScriptRoot
$unitProject = 'Nibbles.UnitTests'
$windowProject = 'Nibbles.Tests'
# More parts than run at once: classes of one count differ much in time.
$windowParts = 9
$atOnce = 4

# The listing's tests, each as Namespace.Class.Method with how many rows of it are listed. A line under the heading that is
# not a test's name is an error, and so is a project with no tests: a test left out here would never run and never be missed.
function Read-Listing([string] $path) {
    $methods = [System.Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $listing = $false
    foreach ($line in Get-Content -LiteralPath $path -Encoding utf8) {
        if ($line -match '^The following Tests are available') { $listing = $true }
        if (-not $listing -or $line -notmatch '^ {4}') { continue }
        if ($line -notmatch '^ {4}(?<name>[^\s(]+\.[^\s(.]+)(\(.*)?$') { throw "Not a test's name in the listing: $line" }
        $name = $Matches.name
        $methods[$name] = 1 + ($methods.ContainsKey($name) ? $methods[$name] : 0)
    }
    # The runner says a project it could not read with these words or with no tests at all, and ends with 0 all the same.
    if (Select-String -LiteralPath $path -Pattern 'Exception discovering tests' -SimpleMatch -Quiet) {
        Write-Host "The tests could not all be listed: see $path."
        exit 1
    }
    foreach ($project in $unitProject, $windowProject) {
        if (-not ($methods.Keys | Where-Object { $_.StartsWith("$project.", [StringComparison]::Ordinal) })) {
            Write-Host "No tests of $project are listed: see $path."
            exit 1
        }
    }
    $methods
}

function Get-Class([string] $method) { $method.Substring(0, $method.LastIndexOf('.')) }

# The parts, in the order they start: name, project, classes with their tests, and whether it runs after the others.
function Get-Parts($methods) {
    $classes = [System.Collections.Generic.SortedDictionary[string, int]]::new([StringComparer]::Ordinal)
    foreach ($method in $methods.Keys) {
        $class = Get-Class $method
        $classes[$class] = $methods[$method] + ($classes.ContainsKey($class) ? $classes[$class] : 0)
    }
    $unit = [pscustomobject]@{ Name = 'unit'; Project = $unitProject; Classes = [System.Collections.Generic.List[string]]::new(); Tests = 0; Last = $false }
    $window = @(1..$windowParts | ForEach-Object {
        [pscustomobject]@{ Name = "window$_"; Project = $windowProject; Classes = [System.Collections.Generic.List[string]]::new(); Tests = 0; Last = $false }
    })
    $servers = [pscustomobject]@{ Name = 'servers'; Project = $windowProject; Classes = [System.Collections.Generic.List[string]]::new(); Tests = 0; Last = $true }
    # Stable, so classes of one size stay in the order of their names and the deal is the same every time.
    foreach ($class in $classes.GetEnumerator() | Sort-Object -Property Value -Descending -Stable) {
        $part = if ($class.Key.StartsWith("$unitProject.", [StringComparison]::Ordinal)) { $unit }
        elseif ($Linux -and $class.Key -cmatch '^Nibbles\.Tests\.(Window\.Server[^.]*|RealServerTests|SudoServerTests)$') { $servers }
        else { $window | Sort-Object -Property Tests -Stable | Select-Object -First 1 }
        $part.Classes.Add($class.Key)
        $part.Tests += $class.Value
    }
    # The order they start in.
    $window = @($window | Sort-Object -Stable -Descending -Property {
        ($_.Classes | Where-Object { $_.StartsWith("$windowProject.Window.", [StringComparison]::Ordinal) } | ForEach-Object { $classes[$_] } | Measure-Object -Sum).Sum
    })
    @($unit) + $window + @($servers) | Where-Object { $_.Classes.Count -gt 0 }
}

# The runner's filter for a part, in a settings file: on the command line it could pass what Windows takes. The dot after
# the class keeps out a class whose name only begins the same, and the namespace before it one whose name only ends so.
function Write-Settings($part, [string] $path) {
    $filter = ''
    if ($part.Project -ne $unitProject) {
        $filter = ($part.Classes | ForEach-Object { 'FullyQualifiedName~' + ($_ -replace '[\\()&|=!~]', '\$0') + '.' }) -join '|'
        $filter = "<TestCaseFilter>$([System.Security.SecurityElement]::Escape($filter))</TestCaseFilter>"
    }
    Set-Content -LiteralPath $path -Encoding utf8 "<?xml version=`"1.0`" encoding=`"utf-8`"?><RunSettings><RunConfiguration>$filter</RunConfiguration></RunSettings>"
}

function Read-Xml([string] $path) {
    $settings = [System.Xml.XmlReaderSettings]::new()
    # A test's output can hold characters such as a terminal's escape.
    $settings.CheckCharacters = $false
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try {
        $xml = [System.Xml.XmlDocument]::new()
        $xml.Load($reader)
        $xml
    }
    finally { $reader.Dispose() }
}

# Judges what a run left in a folder, prints the one list, and answers whether all is well.
function Test-Results([string] $folder) {
    $listed = Read-Listing (Join-Path $folder 'list.txt')
    $ran = [System.Collections.Generic.Dictionary[string, int]]::new([StringComparer]::Ordinal)
    $where = [System.Collections.Generic.Dictionary[string, System.Collections.Generic.List[string]]]::new([StringComparer]::Ordinal)
    $failed = [System.Collections.Generic.List[string]]::new()
    $skipped = [System.Collections.Generic.List[string]]::new()
    $broken = [System.Collections.Generic.List[string]]::new()
    $passed = 0
    foreach ($part in Get-ChildItem -LiteralPath $folder -Directory | Sort-Object Name) {
        $exit = Join-Path $part.FullName 'exit.txt'
        $code = (Test-Path -LiteralPath $exit) ? (Get-Content -LiteralPath $exit -Raw).Trim() : '0'
        $running = @(Get-ChildItem -LiteralPath $part.FullName -Recurse -Filter 'Sequence*.xml' | ForEach-Object {
                (Read-Xml $_.FullName).SelectNodes('//Test[@Completed="False"]') | ForEach-Object { $_.GetAttribute('Name') }
            } | Sort-Object -Unique)
        $log = Join-Path $part.FullName 'log.txt'
        $hung = (Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern 'inactivity time|hang timeout' -Quiet)
        # The runner can call such a run passed, and may leave no list of what was running.
        $errors = Join-Path $part.FullName 'error.txt'
        $aborted = (Test-Path -LiteralPath $errors) -and (Select-String -LiteralPath $errors -Pattern 'test run was aborted' -Quiet)
        $failedHere = 0
        $trx = Join-Path $part.FullName 'results.trx'
        $xml = $null
        if (Test-Path -LiteralPath $trx) {
            try { $xml = Read-Xml $trx }
            catch { $broken.Add("$($part.Name): its results cannot be read: $($_.Exception.Message)") }
        }
        if ($xml) {
            $names = @{}
            foreach ($test in $xml.SelectNodes('//*[local-name()="UnitTest"]')) {
                $method = $test.SelectSingleNode('*[local-name()="TestMethod"]')
                $names[$test.GetAttribute('id')] = "$($method.GetAttribute('className')).$($method.GetAttribute('name'))"
            }
            foreach ($result in $xml.SelectNodes('//*[local-name()="UnitTestResult"]')) {
                $name = $names[$result.GetAttribute('testId')]
                $ran[$name] = 1 + ($ran.ContainsKey($name) ? $ran[$name] : 0)
                if (-not $where.ContainsKey($name)) { $where[$name] = [System.Collections.Generic.List[string]]::new() }
                if (-not $where[$name].Contains($part.Name)) { $where[$name].Add($part.Name) }
                switch ($result.GetAttribute('outcome')) {
                    'Passed' { $passed++ }
                    'NotExecuted' { $skipped.Add($result.GetAttribute('testName')) }
                    default {
                        $message = $result.SelectSingleNode('.//*[local-name()="ErrorInfo"]/*[local-name()="Message"]')
                        $first = $message ? ($message.InnerText -split "`r?`n" | Where-Object { $_.Trim() } | Select-Object -First 1) : $_
                        $failed.Add("$($result.GetAttribute('testName')) [$($part.Name)]: $first")
                        $failedHere++
                    }
                }
            }
        }
        $what = if ($code -eq 'timeout') { 'was ended for taking too long' }
        elseif ($hung) { 'hung' }
        elseif ($running -or $aborted -or -not (Test-Path -LiteralPath $trx)) { 'crashed' }
        elseif ($code -ne '0' -and $failedHere -eq 0) { "ended with code $code and no failed test" }
        if ($what) {
            $test = $running ? "running $($running -join ', ')" : 'the running test is not known'
            $broken.Add("$($part.Name) $what; $test; see log.txt and error.txt in $($part.FullName)")
        }
    }

    $missing = @($listed.Keys | Where-Object { -not $ran.ContainsKey($_) -or $ran[$_] -lt $listed[$_] } | Sort-Object)
    $doubled = @($where.Keys | Where-Object { $where[$_].Count -gt 1 } | Sort-Object | ForEach-Object { "$_ ($($where[$_] -join ', '))" })
    # A part that ended early leaves hundreds: then by class, which says as much.
    if ($missing.Count -gt 20) {
        $missing = @($missing | Group-Object { Get-Class $_ } | ForEach-Object { "$($_.Name) ($($_.Count))" })
    }
    foreach ($section in @(
            @('Failed', $failed), @('Parts that crashed or hung', $broken), @('Did not run', $missing),
            @('Ran in more than one part', $doubled), @('Skipped', $skipped))) {
        if ($section[1].Count -gt 0) {
            Write-Host "`n$($section[0]):"
            $section[1] | ForEach-Object { Write-Host "  $_" }
        }
    }
    $good = $failed.Count + $broken.Count + $missing.Count + $doubled.Count -eq 0
    Write-Host "`n$($good ? 'Passed' : 'FAILED'): $passed passed, $($failed.Count) failed, $($skipped.Count) skipped, of $(($listed.Values | Measure-Object -Sum).Sum) listed."
    $good
}

if ($Deal) {
    foreach ($part in Get-Parts (Read-Listing $Deal)) {
        Write-Host "$($part.Name): $($part.Tests) tests$($part.Last ? ', after the others' : '')"
        $part.Classes | ForEach-Object { Write-Host "  $_" }
    }
    exit 0
}
if ($Check) {
    exit ((Test-Results (Resolve-Path -LiteralPath $Check).Path) ? 0 : 1)
}

$out = Join-Path $root 'artifacts' 'tests'
New-Item -ItemType Directory -Force $out | Out-Null
# Held open for the whole run, and let go by the system however the script ends.
try { $lock = [System.IO.File]::Open((Join-Path $out 'run.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
catch {
    Write-Host "Another test run is going in this folder ($out). Wait for it to end."
    exit 1
}

$started = [System.Collections.Generic.List[object]]::new()
try {
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    # An earlier run's results must never be taken for this one's.
    Get-ChildItem -LiteralPath $out | Where-Object Name -ne 'run.lock' | Remove-Item -Recurse -Force

    dotnet build (Join-Path $root 'Nibbles.slnx') -c $Configuration
    if ($LASTEXITCODE -ne 0) { exit 1 }

    $bin = Join-Path $root 'artifacts' 'bin'
    $dll = { param($project) Join-Path $bin $project $Configuration.ToLowerInvariant() "$project.dll" }
    $list = Join-Path $out 'list.txt'
    foreach ($project in $unitProject, $windowProject) {
        $errors = Join-Path $out "list-errors-$project.txt"
        $lines = dotnet test (& $dll $project) --list-tests 2> $errors
        if ($LASTEXITCODE -ne 0 -or (Get-Item -LiteralPath $errors).Length -gt 0) {
            $lines
            Get-Content -LiteralPath $errors
            Write-Host "The tests of $project could not be listed."
            exit 1
        }
        Add-Content -LiteralPath $list -Encoding utf8 $lines
    }
    $parts = @(Get-Parts (Read-Listing $list))

    foreach ($last in $false, $true) {
        $running = [System.Collections.Generic.List[object]]::new()
        $waiting = [System.Collections.Generic.Queue[object]]::new()
        $parts | Where-Object Last -eq $last | ForEach-Object { $waiting.Enqueue($_) }
        while ($waiting.Count -gt 0 -or $running.Count -gt 0) {
            while ($waiting.Count -gt 0 -and $running.Count -lt $atOnce) {
                $part = $waiting.Dequeue()
                $folder = Join-Path $out $part.Name
                New-Item -ItemType Directory -Force (Join-Path $folder 'pictures') | Out-Null
                Write-Settings $part (Join-Path $folder 'part.runsettings')
                $start = [System.Diagnostics.ProcessStartInfo]::new('dotnet')
                # By the project, not its built library: given the library, the runner writes a dump of a hung test all the same.
                foreach ($argument in @('test', (Join-Path $root 'tests' $part.Project "$($part.Project).csproj"), '-c', $Configuration, '--no-build',
                        '--settings', (Join-Path $folder 'part.runsettings'), '--logger', 'trx;LogFileName=results.trx', '--results-directory', $folder,
                        '--blame-hang', '--blame-hang-timeout', $HangLimit, '--blame-hang-dump-type', 'none')) {
                    $start.ArgumentList.Add($argument)
                }
                $start.WorkingDirectory = $root
                $start.UseShellExecute = $false
                $start.RedirectStandardOutput = $true
                $start.RedirectStandardError = $true
                $start.Environment['NIBBLES_SHOTS'] = Join-Path $folder 'pictures'
                $start.Environment['DOTNET_CLI_UI_LANGUAGE'] = 'en'
                # A build node that stays on would hold the part's output open.
                $start.Environment['MSBUILDDISABLENODEREUSE'] = '1'
                $log = [System.IO.FileStream]::new((Join-Path $folder 'log.txt'), 'Create', 'Write', 'Read')
                $errors = [System.IO.FileStream]::new((Join-Path $folder 'error.txt'), 'Create', 'Write', 'Read')
                $process = [System.Diagnostics.Process]::Start($start)
                $one = [pscustomobject]@{
                    Part = $part; Folder = $folder; Process = $process; Watch = [System.Diagnostics.Stopwatch]::StartNew()
                    Log = $log; Errors = $errors
                    Copies = [System.Threading.Tasks.Task[]]@($process.StandardOutput.BaseStream.CopyToAsync($log), $process.StandardError.BaseStream.CopyToAsync($errors))
                }
                $started.Add($one)
                $running.Add($one)
                Write-Host "$($part.Name): $($part.Tests) tests in $($part.Classes.Count) classes"
            }
            foreach ($one in @($running)) {
                $code = $null
                if ($one.Process.WaitForExit(200)) { $code = "$($one.Process.ExitCode)" }
                elseif ($one.Watch.Elapsed.TotalMinutes -ge $PartMinutes) {
                    $one.Process.Kill($true)
                    $one.Process.WaitForExit()
                    $code = 'timeout'
                }
                if ($null -eq $code) { continue }
                # A program a test left running holds the pipe open: its last words are not waited for.
                [void][System.Threading.Tasks.Task]::WaitAll($one.Copies, 10000)
                $one.Log.Dispose()
                $one.Errors.Dispose()
                Set-Content -LiteralPath (Join-Path $one.Folder 'exit.txt') $code
                Write-Host ('{0}: ended after {1:n0} s' -f $one.Part.Name, $one.Watch.Elapsed.TotalSeconds)
                [void]$running.Remove($one)
            }
        }
    }

    $shots = Join-Path $bin $windowProject $Configuration.ToLowerInvariant() 'shots'
    New-Item -ItemType Directory -Force $shots | Out-Null
    Get-ChildItem -Path (Join-Path $out '*' 'pictures' '*') -File | Copy-Item -Destination $shots -Force

    $good = Test-Results $out
    Write-Host ('Took {0:n0} s. Logs, results and pictures: {1}' -f $watch.Elapsed.TotalSeconds, $out)
    exit ($good ? 0 : 1)
}
finally {
    # Left running only when the script is stopped: what it started, with what that started, and nothing else.
    $started | Where-Object { -not $_.Process.HasExited } | ForEach-Object { $_.Process.Kill($true) }
    $lock.Dispose()
}

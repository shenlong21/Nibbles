using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the way work is run (docs/features/README.md): the ledgers say what the hooks read, the agents and
/// hooks name what is there, the documents the rules name exist; and the counts of what docs/engineering-rules.md lets no
/// more of may only go down.</summary>
public sealed partial class ProcessRulesTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        string? at = AppContext.BaseDirectory;
        while (at is not null && !Directory.Exists(Path.Combine(at, "src", "Nibbles.App")))
        {
            at = Path.GetDirectoryName(at);
        }
        return at ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }

    private static readonly string[] Statuses = ["refining", "approved", "building", "review", "done", "waiting"];

    private static IEnumerable<string> Ledgers() =>
        Directory.EnumerateFiles(Path.Combine(Root, "docs", "features"), "*.md").Where(file => LedgerName().IsMatch(Path.GetFileName(file)));

    [Fact]
    public void Every_ledger_has_a_status_asks_and_items_that_name_their_ask_and_their_evidence()
    {
        List<string> wrong = [];
        foreach (string file in Ledgers())
        {
            string name = Path.GetFileName(file);
            string[] lines = File.ReadAllLines(file);
            string? status = lines.Select(line => StatusLine().Match(line)).FirstOrDefault(match => match.Success)?.Groups[1].Value;
            if (status is null || !Statuses.Contains(status))
            {
                wrong.Add($"{name}: 'status:' is one of {string.Join(", ", Statuses)}, not '{status}'");
            }
            HashSet<string> asks = [.. lines.Select(line => AskLine().Match(line)).Where(match => match.Success).Select(match => match.Groups[1].Value)];
            if (asks.Count == 0)
            {
                wrong.Add($"{name}: no ask under Asks ('- A1 (date) ...'): the owner's words are what the work is checked against");
            }
            HashSet<string> seen = [];
            foreach (string line in lines)
            {
                Match item = ItemLine().Match(line);
                if (!item.Success)
                {
                    continue;
                }
                string id = item.Groups["id"].Value;
                if (!seen.Add(id))
                {
                    wrong.Add($"{name}: {id} is written twice");
                }
                bool ticked = item.Groups["tick"].Value != " ";
                bool dropped = line.Contains("dropped:", StringComparison.Ordinal);
                if (!dropped && !AskReference().Matches(line).Any(match => asks.Contains(match.Value)))
                {
                    wrong.Add($"{name}: {id} names no ask of this ledger, as (A1): an item serves an ask");
                }
                if (ticked && !dropped && !line.Contains("evidence:", StringComparison.Ordinal))
                {
                    wrong.Add($"{name}: {id} is ticked without '— evidence: ...'");
                }
                if (!ticked && status == "done")
                {
                    wrong.Add($"{name}: {id} is open in a feature marked done");
                }
            }
        }
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>The most lines docs/STATUS.md may have: a page that is read whole. What is finished is in its ledger.</summary>
    private const int StatusMost = 100;

    [Fact]
    public void The_status_page_has_every_open_ledger_no_finished_one_and_stays_a_page()
    {
        string[] page = File.ReadAllLines(Path.Combine(Root, "docs", "STATUS.md"));
        List<string> wrong = [];
        HashSet<string> now = Linked(page, "## Now"), backlog = Linked(page, "## Backlog");
        foreach (string file in Ledgers())
        {
            string name = Path.GetFileName(file);
            string? status = File.ReadLines(file).Select(line => StatusLine().Match(line)).FirstOrDefault(match => match.Success)?.Groups[1].Value;
            switch (status)
            {
                case "done" when now.Contains(name):
                    wrong.Add($"{name} is done: take it out of Now");
                    break;
                case "waiting" when !backlog.Contains(name) || now.Contains(name):
                    wrong.Add($"{name} is waiting: link it in Backlog, and not in Now");
                    break;
                case not ("done" or "waiting") when !now.Contains(name):
                    wrong.Add($"{name} is '{status}': link it in Now");
                    break;
            }
        }
        if (page.Length > StatusMost)
        {
            wrong.Add($"{page.Length} lines (at most {StatusMost}): what is finished is in its ledger, details are in the file a line links to");
        }
        Assert.True(wrong.Count == 0, "docs/STATUS.md:" + Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    /// <summary>The ledgers a section of a page links to, by file name.</summary>
    private static HashSet<string> Linked(string[] page, string section) =>
        [.. page.SkipWhile(line => line != section).Skip(1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal))
            .SelectMany(line => LedgerLink().Matches(line)).Select(match => match.Groups[1].Value)];

    [Fact]
    public void Every_agent_says_its_name_what_it_is_for_and_its_model()
    {
        string[] agents = Directory.GetFiles(Path.Combine(Root, ".claude", "agents"), "*.md");
        Assert.Contains(agents, file => Path.GetFileNameWithoutExtension(file) == "reviewer");
        foreach (string file in agents)
        {
            string text = File.ReadAllText(file);
            string name = Path.GetFileNameWithoutExtension(file);
            Assert.True(text.StartsWith("---", StringComparison.Ordinal), $"{name}: starts with its front matter");
            Assert.Matches($"(?m)^name: {Regex.Escape(name)}\\s*$", text);
            Assert.Matches("(?m)^description: .{20,}", text);
            Assert.Matches("(?m)^model: (opus|sonnet|haiku)\\s*$", text);
        }
    }

    [Fact]
    public void Every_hook_runs_a_script_that_is_there()
    {
        using JsonDocument settings = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, ".claude", "settings.json")));
        List<string> commands = [.. settings.RootElement.GetProperty("hooks").EnumerateObject()
            .SelectMany(hook => hook.Value.EnumerateArray())
            .SelectMany(entry => entry.GetProperty("hooks").EnumerateArray())
            .Select(hook => hook.GetProperty("command").GetString() ?? string.Empty)];
        Assert.NotEmpty(commands);
        foreach (string command in commands)
        {
            Match script = HookScript().Match(command);
            Assert.True(script.Success, $"'{command}' runs a script in .claude/hooks");
            Assert.True(File.Exists(Path.Combine(Root, ".claude", "hooks", script.Groups[1].Value)), $"{script.Groups[1].Value} is there");
        }
    }

    [Fact]
    public void The_files_the_rules_name_are_there()
    {
        string[] sources = ["CLAUDE.md", "docs/features/README.md", "docs/working-agreement.md", "docs/engineering-rules.md"];
        List<string> missing = [];
        foreach (string source in sources)
        {
            foreach (Match named in NamedPath().Matches(File.ReadAllText(Path.Combine(Root, source))))
            {
                string path = named.Groups[1].Value.TrimEnd('/');
                if (!File.Exists(Path.Combine(Root, path)) && !Directory.Exists(Path.Combine(Root, path)))
                {
                    missing.Add($"{source} names {path}, which is not there");
                }
            }
        }
        Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void Every_package_Nibbles_ships_is_in_the_notices()
    {
        string notices = File.ReadAllText(Path.Combine(Root, "THIRD_PARTY_NOTICES.md"));
        IEnumerable<string> projects = Directory.GetFiles(Path.Combine(Root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Append(Path.Combine(Root, "Directory.Build.props"));
        List<string> missing = [.. projects
            .SelectMany(project => ShippedPackage().Matches(File.ReadAllText(project)).Select(match => match.Groups[1].Value))
            .Distinct()
            .Where(package => !notices.Contains(package, StringComparison.OrdinalIgnoreCase))];
        Assert.True(missing.Count == 0, "Name each in THIRD_PARTY_NOTICES.md with its licence: " + string.Join(", ", missing));
    }

    // The counts that may only go down: lower the number here when some are taken away; never raise it.
    private const int AsyncVoidMost = 56;
    private const int DiscardedTasksMost = 24;
    private const int TestSleepsMost = 3;

    [Fact]
    public void No_more_async_void_or_discarded_tasks_than_there_were()
    {
        string[] code = [.. CodeFiles("src").Select(File.ReadAllText)];
        int asyncVoid = code.Sum(text => AsyncVoid().Matches(text).Count);
        int discarded = code.Sum(text => DiscardedTask().Matches(text).Count);
        Assert.True(asyncVoid <= AsyncVoidMost, $"{asyncVoid} 'async void' (at most {AsyncVoidMost}): await it, or report it through UnawaitedWork");
        Assert.True(discarded <= DiscardedTasksMost, $"{discarded} bare '_ =' (at most {DiscardedTasksMost}): unawaited work goes through UnawaitedWork");
    }

    [Fact]
    public void No_more_fixed_sleeps_in_the_tests_than_there_were()
    {
        int sleeps = CodeFiles("tests").Sum(file => FixedSleep().Matches(File.ReadAllText(file)).Count);
        Assert.True(sleeps <= TestSleepsMost, $"{sleeps} Thread.Sleep or Task.Delay in tests (at most {TestSleepsMost}): wait for what you check with Headless.Until");
    }

    private static IEnumerable<string> CodeFiles(string folder) =>
        Directory.EnumerateFiles(Path.Combine(Root, folder), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.EndsWith(nameof(ProcessRulesTests) + ".cs", StringComparison.Ordinal));

    [Fact]
    public void The_git_guard_refuses_a_push_and_lets_a_status_through()
    {
        if (Pwsh() is not { } pwsh)
        {
            return;
        }
        string guard = Path.Combine(Root, ".claude", "hooks", "guard-git.ps1");
        Assert.Contains("\"deny\"", Run(pwsh, guard, """{"tool_input":{"command":"git push origin main"}}"""));
        Assert.Contains("\"deny\"", Run(pwsh, guard, """{"tool_input":{"command":"git commit --no-verify -m x"}}"""));
        Assert.DoesNotContain("deny", Run(pwsh, guard, """{"tool_input":{"command":"git status"}}"""));
    }

    [Fact]
    public void The_stop_hook_holds_a_done_feature_with_an_open_item_and_lets_a_clean_one_go()
    {
        if (Pwsh() is not { } pwsh)
        {
            return;
        }
        string copy = Directory.CreateTempSubdirectory("nibbles-hooks-").FullName;
        try
        {
            string hooks = Path.Combine(copy, ".claude", "hooks");
            Directory.CreateDirectory(hooks);
            foreach (string script in new[] { "Ledgers.ps1", "stop-ledger.ps1" })
            {
                File.Copy(Path.Combine(Root, ".claude", "hooks", script), Path.Combine(hooks, script));
            }
            string features = Path.Combine(copy, "docs", "features");
            Directory.CreateDirectory(features);
            string ledger = Path.Combine(features, "2099-01-01-probe.md");
            string stop = Path.Combine(hooks, "stop-ledger.ps1");

            File.WriteAllText(ledger, "status: done\n- A1 (2099-01-01) \"x\"\n- [x] R1 one (A1) — evidence: T\n- [ ] R2 two (A1)\n");
            Assert.Contains("\"block\"", Run(pwsh, stop, """{"stop_hook_active":false}"""));
            Assert.DoesNotContain("block", Run(pwsh, stop, """{"stop_hook_active":true}"""));

            File.WriteAllText(ledger, "status: done\n- A1 (2099-01-01) \"x\"\n- [x] R1 one (A1) — evidence: T\n");
            Assert.DoesNotContain("block", Run(pwsh, stop, """{"stop_hook_active":false}"""));
        }
        finally
        {
            Directory.Delete(copy, true);
        }
    }

    private static string? Pwsh() =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder, OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh"))
            .FirstOrDefault(File.Exists);

    private static string Run(string pwsh, string script, string input)
    {
        ProcessStartInfo start = new(pwsh) { RedirectStandardInput = true, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (string argument in new[] { "-NoProfile", "-File", script })
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.StandardInput.Write(input);
        process.StandardInput.Close();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return output;
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-.+\.md$")]
    private static partial Regex LedgerName();

    [GeneratedRegex(@"\(features/([\w.-]+\.md)\)")]
    private static partial Regex LedgerLink();

    [GeneratedRegex(@"^status:\s*(\S+)")]
    private static partial Regex StatusLine();

    [GeneratedRegex(@"^- (A\d+) ")]
    private static partial Regex AskLine();

    [GeneratedRegex(@"^\s*- \[(?<tick>[ xX])\] (~~)?(?<id>R\d+)")]
    private static partial Regex ItemLine();

    [GeneratedRegex(@"\bA\d+\b")]
    private static partial Regex AskReference();

    [GeneratedRegex(@"\.claude/hooks/([\w-]+\.ps1)")]
    private static partial Regex HookScript();

    [GeneratedRegex(@"`((?:docs|src|tests|\.claude)/[\w./-]+)`")]
    private static partial Regex NamedPath();

    [GeneratedRegex(@"<PackageReference Include=""([^""]+)"" />")]
    private static partial Regex ShippedPackage();

    [GeneratedRegex(@"\basync void\b")]
    private static partial Regex AsyncVoid();

    [GeneratedRegex(@"(?m)^\s*_ = ")]
    private static partial Regex DiscardedTask();

    [GeneratedRegex(@"\b(Thread\.Sleep|Task\.Delay)\(")]
    private static partial Regex FixedSleep();
}

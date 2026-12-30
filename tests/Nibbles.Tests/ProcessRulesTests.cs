using System.IO.Enumeration;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Nibbles.Tests;

/// <summary>What holds the way work is run (docs/features/README.md): the ledgers say what the hooks read, the agents and
/// hooks name what is there, the documents the rules name exist; and the counts of what docs/engineering-rules.md lets no
/// more of may only go down.</summary>
public sealed partial class ProcessRulesTests
{
    private static readonly string Root = Scripts.Root;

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

    /// <summary>Ledgers named after this day follow the rules of paths, plans and crash checks; older ones are left as they
    /// are.</summary>
    private const string OldWayEnds = "2026-12-29";

    private static readonly string[] CrashLines = ["Killed while:", "Files and unsaved text:", "Settings:", "Left behind:"];

    private static bool IsNew(string name) => string.CompareOrdinal(name[..OldWayEnds.Length], OldWayEnds) > 0;

    private static string? Status(string[] lines) =>
        lines.Select(line => StatusLine().Match(line)).FirstOrDefault(match => match.Success)?.Groups[1].Value;

    private static IEnumerable<string> Section(string[] lines, string heading) =>
        lines.SkipWhile(line => line.TrimEnd() != heading).Skip(1).TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal));

    private static (string Name, string[] Lines)[] ReadLedgers() =>
        [.. Ledgers().Select(file => (Path.GetFileName(file), File.ReadAllLines(file)))];

    private static string? PathFault(string name, string[] lines)
    {
        string? path = lines.FirstOrDefault(line => line.StartsWith("path:", StringComparison.Ordinal));
        return !IsNew(name) || path is not null && PathLine().IsMatch(path)
            ? null
            : $"{name}: write 'path: small' or 'path: full' under 'status:'; one that was small and is not is 'path: full, was small: <why>'";
    }

    [Fact]
    public void A_ledger_says_its_path_and_a_changed_one_why()
    {
        const string name = "2027-01-01-x.md";
        Assert.NotNull(PathFault(name, ["status: refining"]));
        Assert.NotNull(PathFault(name, ["path: <small or full>"]));
        Assert.NotNull(PathFault(name, ["path: full, was small:"]));
        Assert.NotNull(PathFault(name, ["path: full (was small)"]));
        Assert.Null(PathFault(name, ["path: small"]));
        Assert.Null(PathFault(name, ["path: full"]));
        Assert.Null(PathFault(name, ["path: full, was small: it changes how files are saved"]));
        Assert.Null(PathFault("2026-12-29-x.md", ["status: refining"]));

        string[] wrong = [.. ReadLedgers().Select(ledger => PathFault(ledger.Name, ledger.Lines)).OfType<string>()];
        Assert.True(wrong.Length == 0, string.Join(Environment.NewLine, wrong));
    }

    private static string? CrashFault(string name, string[] lines)
    {
        if (!IsNew(name) || Status(lines) != "done")
        {
            return null;
        }
        string[] section = [.. Section(lines, "## Crash check")];
        bool Filled(string label) => section.Any(line =>
            line.StartsWith(label, StringComparison.Ordinal) && line[label.Length..].Trim() is { Length: > 0 } said && !said.StartsWith('<'));
        return Filled("None:") || CrashLines.All(Filled)
            ? null
            : $"{name} is done without its crash check: under '## Crash check' fill {string.Join(" ", CrashLines)} each on its line, or write 'None: <why>'";
    }

    [Fact]
    public void A_feature_is_not_done_without_its_crash_check()
    {
        const string name = "2027-01-01-x.md";
        string[] filled = [.. CrashLines.Select(label => label + " nothing lost")];
        Assert.NotNull(CrashFault(name, ["status: done"]));
        Assert.NotNull(CrashFault(name, ["status: done", "## Crash check", "## Review", "None: not here"]));
        Assert.NotNull(CrashFault(name, ["status: done", "## Crash check", "None:"]));
        Assert.NotNull(CrashFault(name, ["status: done", "## Crash check", .. filled[..3], CrashLines[3]]));
        Assert.Null(CrashFault(name, ["status: done", "## Crash check", .. filled]));
        Assert.Null(CrashFault(name, ["status: done", "## Crash check", "None: it keeps, writes and starts nothing"]));
        Assert.Null(CrashFault(name, ["status: review"]));
        Assert.Null(CrashFault("2026-12-29-x.md", ["status: done"]));

        string[] template = File.ReadAllLines(Path.Combine(Root, "docs", "features", "_template.md"));
        Assert.All(CrashLines, label => Assert.Contains(label, Section(template, "## Crash check")));
        Assert.NotNull(CrashFault(name, ["status: done", .. template.Where(line => !line.StartsWith("status:", StringComparison.Ordinal))]));

        string[] wrong = [.. ReadLedgers().Select(ledger => CrashFault(ledger.Name, ledger.Lines)).OfType<string>()];
        Assert.True(wrong.Length == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>What the <c>Files:</c> lines of a ledger's plan name.</summary>
    private static string[] PlannedFiles(string[] lines) =>
        [.. Section(lines, "## Plan").Select(line => FilesLine().Match(line)).Where(match => match.Success)
            .SelectMany(match => match.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries))
            .Select(file => file.Trim('`', '.', ' ').Replace('\\', '/'))
            .Where(file => file.Length > 0 && !file.StartsWith('<'))];

    /// <summary>Whether two names of a plan can mean one file: the same, a pattern that takes the other, or a folder (ending
    /// in '/') that holds it.</summary>
    private static bool Overlap(string one, string other) =>
        FileSystemName.MatchesSimpleExpression(one, other) || FileSystemName.MatchesSimpleExpression(other, one)
        || one.EndsWith('/') && other.StartsWith(one, StringComparison.OrdinalIgnoreCase)
        || other.EndsWith('/') && one.StartsWith(other, StringComparison.OrdinalIgnoreCase);

    private static List<string> PlanFaults(IEnumerable<(string Name, string[] Lines)> ledgers)
    {
        List<string> wrong = [];
        List<(string Name, string[] Files, string[] Shared)> open = [];
        foreach ((string name, string[] lines) in ledgers.Where(ledger => IsNew(ledger.Name)))
        {
            string? status = Status(lines);
            string[] files = PlannedFiles(lines);
            if (files.Length == 0 && status is "building" or "review" or "done")
            {
                wrong.Add($"{name}: name the files the plan changes on 'Files:' lines under '## Plan'");
            }
            if (status is "building" or "review")
            {
                string[] shared = [.. Section(lines, "## Plan").Select(line => SharedLine().Match(line)).Where(match => match.Success)
                    .Select(match => match.Groups[1].Value.Trim().Replace('\\', '/'))];
                open.Add((name, files, shared));
            }
        }
        for (int i = 0; i < open.Count; i++)
        {
            foreach ((string name, string[] files, string[] shared) in open.Skip(i + 1))
            {
                string[] why = [.. open[i].Shared, .. shared];
                wrong.AddRange(open[i].Files.SelectMany(one => files.Where(other => Overlap(one, other)).Select(other => (one, other)))
                    .Where(pair => !why.Any(file => Overlap(file, pair.one) || Overlap(file, pair.other)))
                    .Select(pair => $"{open[i].Name} and {name} both change {pair.one}: build one after the other, or write 'Shared: {pair.one}: <why>' in a plan"));
            }
        }
        return wrong;
    }

    [Fact]
    public void Two_plans_that_change_one_file_say_why()
    {
        static (string, string[]) Plan(string name, params string[] plan) => (name, ["status: building", "## Plan", .. plan, "## Review"]);

        (string, string[]) first = Plan("2027-01-01-a.md", "Files: `src/a.cs`, src/b.cs");
        Assert.NotEmpty(PlanFaults([first, Plan("2027-01-02-b.md", "1. Files: src/b.cs")]));
        Assert.NotEmpty(PlanFaults([first, Plan("2027-01-02-b.md", "   Files: src/*.cs")]));
        Assert.NotEmpty(PlanFaults([first, Plan("2027-01-02-b.md", "- Files: src/")]));
        Assert.NotEmpty(PlanFaults([Plan("2027-01-02-b.md", "no files named")]));
        Assert.Empty(PlanFaults([first, Plan("2027-01-02-b.md", "Files: src/b.cs", "Shared: src/b.cs: one adds a method at its end")]));
        Assert.Empty(PlanFaults([first, Plan("2027-01-02-b.md", "Files: src/c.cs")]));
        Assert.Empty(PlanFaults([first, Plan("2026-12-29-old.md", "Files: src/b.cs")]));

        List<string> wrong = PlanFaults(ReadLedgers());
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>Words of the way work was run before, which no rule, agent or hook says any more.</summary>
    private static readonly string[] OldWords =
    [
        "Work on a branch, never on `main`",
        "no commit on `main`",
        "A fix skips steps 2 to 5",
        "fixes it or has a worker fix it",
        "so that it is not lost on a branch",
        "`dotnet test Nibbles.slnx`) once",
        "Run `dotnet build Nibbles.slnx` and `dotnet test Nibbles.slnx`",
        "All of it must pass before a merge",
        "Give the owner the merge and push commands",
    ];

    /// <summary>What a file of the rules has to say of the new way.</summary>
    private static readonly (string File, string Says)[] NewWords =
    [
        ("docs/features/README.md", "pwsh scripts/test.ps1"),
        ("docs/features/README.md", "before a release"),
        ("docs/features/README.md", "cherry-pick"),
        ("docs/working-agreement.md", "git config core.hooksPath .githooks"),
        (".claude/agents/worker.md", "tests of what you changed"),
        (".claude/agents/reviewer.md", "pwsh scripts/test.ps1"),
        (".claude/agents/reviewer.md", "Linux was needed"),
    ];

    /// <summary>A text on one line, so that words are found wherever its lines break.</summary>
    private static string Flat(string text) => Spaces().Replace(text, " ");

    private static string[] OldIn(string text) => [.. OldWords.Where(words => Flat(text).Contains(words, StringComparison.OrdinalIgnoreCase))];

    [Fact]
    public void The_rules_say_the_new_way()
    {
        Assert.NotEmpty(OldIn("- Work on a branch, never\r\n  on `main`."));
        Assert.Empty(OldIn("The main folder stays on `main`; code is changed in a worktree."));

        IEnumerable<string> files = new[] { "CLAUDE.md", "docs/working-agreement.md", "docs/features/README.md", "docs/features/_template.md", "docs/engineering-rules.md", ".githooks/pre-commit" }
            .Select(file => Path.Combine(Root, file))
            .Concat(Directory.GetFiles(Path.Combine(Root, ".claude", "agents"), "*.md"))
            .Concat(Directory.GetFiles(Path.Combine(Root, ".claude", "hooks"), "*.ps1"));
        List<string> wrong = [.. files.SelectMany(file => OldIn(File.ReadAllText(file))
            .Select(words => $"{Path.GetRelativePath(Root, file)} still says \"{words}\": say what docs/features/README.md says"))];
        wrong.AddRange(NewWords.Where(said => !Flat(File.ReadAllText(Path.Combine(Root, said.File))).Contains(said.Says, StringComparison.OrdinalIgnoreCase))
            .Select(said => $"{said.File} does not say \"{said.Says}\""));
        Assert.True(wrong.Count == 0, string.Join(Environment.NewLine, wrong));
    }

    /// <summary>What is wrong with where an agent's instructions have it work, or nothing.</summary>
    private static string? FolderFault(string name, string text)
    {
        if (OwnWorktree().IsMatch(text))
        {
            return $"{name}: take 'isolation:' out, an agent works in the folder its session or brief gives it";
        }
        string? folder = text.ReplaceLineEndings("\n").Split("\n\n").FirstOrDefault(part => part.StartsWith("**Your folder.**", StringComparison.Ordinal));
        return folder is not null && folder.Contains("worktree", StringComparison.Ordinal)
            ? null
            : $"{name}: say under '**Your folder.**' when it works in the main folder and when in the feature's worktree";
    }

    [Fact]
    public void The_agents_work_in_the_folder_they_are_given()
    {
        Assert.NotNull(FolderFault("x", "---\nisolation: worktree\n---\n\n**Your folder.** The worktree."));
        Assert.NotNull(FolderFault("x", "---\nname: x\n---\n\nYou build."));
        Assert.Null(FolderFault("x", "---\nname: x\n---\n\n**Your folder.** The feature's worktree."));

        string[] wrong = [.. Directory.GetFiles(Path.Combine(Root, ".claude", "agents"), "*.md")
            .Select(file => FolderFault(Path.GetFileName(file), File.ReadAllText(file))).OfType<string>()];
        Assert.True(wrong.Length == 0, string.Join(Environment.NewLine, wrong));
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

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-.+\.md$")]
    private static partial Regex LedgerName();

    [GeneratedRegex(@"^path:\s*(small|full|full, was small:\s*[^<\s].*?)\s*$")]
    private static partial Regex PathLine();

    [GeneratedRegex(@"^\s*(?:(?:[-*]|\d+\.)\s+)?Files:(.*)$")]
    private static partial Regex FilesLine();

    [GeneratedRegex(@"^\s*(?:(?:[-*]|\d+\.)\s+)?Shared:\s*`?([^`:]+)`?:\s*[^<\s]")]
    private static partial Regex SharedLine();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?m)^isolation:")]
    private static partial Regex OwnWorktree();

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

using System.Collections.Concurrent;
using System.Text.Json;
using Xunit;

namespace Nibbles.Tests;

/// <summary>The hooks that hold how work is run (docs/features/README.md), each tried on what it must refuse and what it
/// must let through: the real scripts, in a scratch repository with a worktree. Nothing here acts on this repository.</summary>
public sealed class HookRulesTests : IDisposable
{
    private const string Probe = "docs/features/2099-01-01-probe.md";

    private readonly List<Scratch> _scratches = [];

    [Fact]
    public void The_main_folder_commits_on_main_and_one_ledger_at_a_time()
    {
        Scratch scratch = New();
        string main = scratch.Main;

        scratch.Write(main, Probe, Ledger("refining"));
        scratch.Write(main, "docs/STATUS.md", "changed\n");
        Passes(scratch.Commit(main), "one ledger and the status page");

        scratch.Write(main, Probe, Ledger("approved"));
        scratch.Write(main, "docs/features/2099-01-02-other.md", Ledger("refining"));
        Refused(scratch.Commit(main), "one ledger", "two ledgers, the second perhaps another session's");
        Passes(scratch.Git(main, "commit", "-q", "-m", "x", "--", Probe), "one ledger by path while another is staged");
        scratch.Undo(main);

        scratch.Done(main, "switch", "-q", "-c", "other");
        scratch.Write(main, "docs/note.md", "note\n");
        Refused(scratch.Commit(main), "stays on main", "another branch in the main folder");
        scratch.Undo(main);
        scratch.Done(main, "switch", "-q", "--detach", "main");
        scratch.Write(main, "docs/note.md", "note\n");
        Refused(scratch.Commit(main), "stays on main", "no branch in the main folder");
    }

    [Fact]
    public void Only_documents_are_committed_on_main()
    {
        Scratch scratch = New();
        string main = scratch.Main;

        foreach (string code in new[] { "a.cs", "a b.cs", "é.cs", "src/notes.md", "site/index.md", ".claude/agents/x.md", "docs/a.txt", "src/é.cs" })
        {
            scratch.Write(main, code, "x\n");
            Refused(scratch.Commit(main), "Cut a worktree", code);
            scratch.Undo(main);
        }
        foreach (string document in new[] { "README.md", "docs/a b.md", "docs/é.md", "docs/features/note.MD" })
        {
            scratch.Write(main, document, "x\n");
            Passes(scratch.Commit(main), document);
        }

        scratch.Write(main, "code.cs", "changed\n");
        Refused(scratch.Git(main, "commit", "-q", "-a", "-m", "x"), "Cut a worktree", "commit -a");
        Refused(scratch.Git(scratch.Base, "-C", main, "commit", "-q", "-a", "-m", "x"), "Cut a worktree", "git -C from another folder");
        scratch.Undo(main);
        scratch.Done(main, "mv", "code.cs", "code.md");
        Refused(scratch.Git(main, "commit", "-q", "-m", "x"), "Cut a worktree", "code renamed to a document");
        scratch.Undo(main);
        scratch.Done(main, "rm", "-q", "code.cs");
        Refused(scratch.Git(main, "commit", "-q", "-m", "x"), "Cut a worktree", "code deleted");
        scratch.Undo(main);

        scratch.Write(scratch.Tree, "new.cs", "x\n");
        Passes(scratch.Commit(scratch.Tree), "code in a worktree");
        Passes(scratch.Git(main, "merge", "-q", "--no-ff", "--no-edit", "feature/x"), "a merge with code");

        scratch.Write(scratch.Tree, "code.cs", "the branch's\n");
        Passes(scratch.Commit(scratch.Tree), "code in a worktree");
        scratch.Write(main, "code.cs", "main's\n");
        scratch.Setup(main);
        Assert.NotEqual(0, scratch.Git(main, "merge", "-q", "--no-ff", "feature/x").Code);
        scratch.Write(main, "code.cs", "both\n");
        scratch.Done(main, "add", "-A");
        Passes(scratch.Git(main, "commit", "-q", "--no-edit"), "a merge concluded after a conflict");

        string first = Path.Combine(scratch.Base, "first");
        scratch.Init(first);
        scratch.Write(first, ".githooks/pre-commit", File.ReadAllText(Path.Combine(Scripts.Root, ".githooks", "pre-commit")));
        Executable(Path.Combine(first, ".githooks", "pre-commit"));
        scratch.Write(first, "a.cs", "x\n");
        scratch.Done(first, "add", "a.cs");
        Refused(scratch.Git(first, "commit", "-q", "-m", "x"), "Cut a worktree", "code in a repository's first commit");
        scratch.Done(first, "rm", "-q", "--cached", "a.cs");
        scratch.Write(first, "a.md", "x\n");
        scratch.Done(first, "add", "a.md");
        Passes(scratch.Git(first, "commit", "-q", "-m", "x"), "a document in a repository's first commit");
    }

    [Fact]
    public void A_ledger_and_the_status_page_have_one_place()
    {
        Scratch scratch = New();
        string main = scratch.Main;

        scratch.Write(scratch.Tree, "docs/STATUS.md", "changed on a branch\n");
        Refused(scratch.Commit(scratch.Tree), "on main only", "the status page on a branch");
        scratch.Undo(scratch.Tree);

        scratch.Write(main, Probe, Ledger("approved"));
        Passes(scratch.Commit(main), "the status page's line and the ledger on main");
        scratch.Write(main, Probe, Ledger("building"));
        Passes(scratch.Commit(main), "the plan's commit, before the branch has any");

        scratch.Write(scratch.Tree, "new.cs", "x\n");
        Passes(scratch.Commit(scratch.Tree), "the first commit of the build");
        foreach (string status in new[] { "building", "done" })
        {
            scratch.Write(main, Probe, Ledger(status) + "- A2 (2099-01-01) \"more\"\n");
            Refused(scratch.Commit(main), "live copy", $"main's copy, set {status}, while the branch is not merged");
            scratch.Undo(main);
        }
        scratch.Done(main, "rm", "-q", Probe);
        Refused(scratch.Git(main, "commit", "-q", "-m", "x"), "live copy", "the ledger taken away while it is built");
        scratch.Undo(main);

        scratch.Write(main, Probe, Ledger("waiting"));
        Passes(scratch.Commit(main), "set waiting");
        scratch.Write(main, Probe, Ledger("building"));
        Passes(scratch.Commit(main), "taken up again");

        scratch.Done(main, "merge", "-q", "--no-ff", "--no-edit", "-X", "ours", "feature/x");
        scratch.Write(main, Probe, Ledger("done"));
        Passes(scratch.Commit(main), "closed once merged");
    }

    [Fact]
    public void A_third_feature_is_not_started()
    {
        Scratch scratch = New();
        string main = scratch.Main;
        static string Feature(int day) => $"docs/features/2099-02-0{day}-f.md";

        foreach ((int day, string status) in new[] { (1, "building"), (2, "review") })
        {
            scratch.Write(main, Feature(day), Ledger(status, $"f{day}"));
            Passes(scratch.Commit(main), "the first and second feature");
        }
        scratch.Write(main, Feature(3), Ledger("building", "f3"));
        Scripts.Answer third = scratch.Commit(main);
        Refused(third, "no more than two", "a third feature");
        Assert.Contains(Feature(1), third.Error);
        Assert.Contains(Feature(2), third.Error);
        scratch.Undo(main);
        scratch.Write(main, Feature(3), Ledger("refining", "f3"));
        Passes(scratch.Commit(main), "a third being refined");

        foreach (int day in new[] { 4, 5, 6, 7 })
        {
            scratch.Write(main, Feature(day), Ledger("review", $"f{day}"));
        }
        scratch.Setup(main);
        scratch.Write(main, Feature(4), Ledger("building", "f4"));
        Passes(scratch.Commit(main), "one of six open going back to building: no more than before");
        scratch.Write(main, Feature(4), Ledger("done", "f4"));
        Passes(scratch.Commit(main), "six open going to five");
        scratch.Write(main, Feature(3), Ledger("building", "f3"));
        Refused(scratch.Commit(main), "no more than two", "one more while five are open");
    }

    [Fact]
    public void Code_is_not_edited_in_the_main_folder()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        string main = scratch.Main, tree = scratch.Tree;
        // A worktree is let through because it is one, not only where Git also ignores it.
        scratch.Write(main, ".gitignore", "ignored/\n");
        List<(string Input, bool Refused)> cases = [];
        void Case(string file, bool refused, string tool = "file_path", string? cwd = null) =>
            cases.Add((Json(new { cwd = cwd ?? main, tool_input = new Dictionary<string, string> { [tool] = file } }), refused));

        Case(Path.Combine(main, "src", "a.cs"), true);
        Case(Path.Combine(main, "new folder", "a b.cs"), true);
        Case(Path.Combine(main, ".claude", "hooks", "x.ps1"), true);
        Case(Path.Combine(main, ".claude", "agents", "x.md"), true);
        Case(Path.Combine(main, "src", "x.md"), true);
        Case(Path.Combine(main, ".git", "config"), true);
        Case(Path.Combine("src", "a.cs"), true);
        Case(Path.Combine(main, "notes.ipynb"), true, "notebook_path");
        Case(Path.Combine(tree, "..", "..", "..", "src", "a.cs"), true);
        if (OperatingSystem.IsWindows())
        {
            Case(Path.Combine(main.ToUpperInvariant(), "SRC", "A.cs"), true);
        }
        Case(Path.Combine(tree, "src", "a.cs"), false);
        Case(Path.Combine("src", "a.cs"), false, cwd: tree);
        Case(Path.Combine(main, "docs", "a.md"), false);
        Case(Path.Combine(main, "README.md"), false);
        Case(Path.Combine(main, "ignored", "a.cs"), false);
        Case(Path.Combine(scratch.Base, "outside.cs"), false);
        cases.Add(("not json", false));
        cases.Add((string.Empty, false));
        cases.Add(("{}", false));

        Judged(scratch, main, "guard-files.ps1", cases);
        // A session in a worktree may run the worktree's copy of the script: it judges the main folder all the same.
        Judged(scratch, tree, "guard-files.ps1", [cases[0], cases[^4]]);
    }

    [Fact]
    public void A_worktree_goes_only_without_force()
    {
        Scratch scratch = New();
        if (Scripts.Pwsh is not null)
        {
            Guarded(scratch,
                refused:
                [
                    "git worktree remove --force .claude/worktrees/x", "git worktree remove x -f", "git -C \"a b\" worktree remove --forc x",
                    "git branch -D x", "git branch -df x", "git branch --delete --force x", "git branch -d -f x",
                ],
                allowed: ["git worktree remove .claude/worktrees/x", "git branch -d x", "git worktree add .claude/worktrees/x -b y main", "git branch --list"]);
        }

        // What the guard lets through, Git itself refuses while work would be lost.
        scratch.Write(scratch.Tree, "new.cs", "x\n");
        Assert.NotEqual(0, scratch.Git(scratch.Main, "worktree", "remove", scratch.Tree).Code);
        Passes(scratch.Commit(scratch.Tree), "code in a worktree");
        scratch.Done(scratch.Main, "worktree", "remove", scratch.Tree);
        Assert.NotEqual(0, scratch.Git(scratch.Main, "branch", "-d", "feature/x").Code);
    }

    [Fact]
    public void A_word_in_a_text_is_not_a_command()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        Guarded(scratch,
            refused:
            [
                "git push", "git push origin main", "git -C x push", "git -C \"a folder\" push", "git -c a.b=c --no-pager push",
                "cd x && git push", "cd \"a folder\" && git push", "git status; git push", "git status\ngit push", "(git push)",
                "git push 2>&1 | tail", "git stash push; git push", "git subtree push --prefix=a r b",
                "/usr/bin/git push", "\"git\" push", "git \"push\"", "\"C:/Program Files/Git/cmd/git.exe\" push",
                "git \\\npush", "echo it\\'s && git push", "# don't\ngit push", "git log --grep=\"a b\" && git push",
                "git -C $(pwd) push", "git -C ${dir} push", "x=$(git push)", "echo `git push`",
                "echo \"$(git push)\"", "echo \"`git push`\"", "git commit -m \"$(date): git push later\"",
                "bash <<'EOF'\ngit push\nEOF", "cat <<EOF | sh\ngit push\nEOF", "cat <<EOF\n$(git push)\nEOF",
                "cat <<'EOF'\ntext\nEOF\ngit push", "echo \"git push\" | bash", "bash <<< \"git push\"", "pwsh -c \"git push\"",
                "ssh host \"git push\"", "eval 'git push'", "echo \"a && git push",
                "git commit --no-verify -m x", "git commit --no-veri -m x", "git commit -n -m x", "git commit -anm x",
                "git merge --no-verify x",
                "git config core.hooksPath x", "git config --local core.hooksPath .githooks", "git config --unset core.hooksPath",
                "git config set core.hooksPath x", "git config core.hooksPath \"\"", "git config --remove-section core",
                "git config --edit", "git -c core.hooksPath=/dev/null commit -m x",
                "\"C:/Program Files/Git/bin/bash.exe\" -c \"git push\"",
                "GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=core.hooksPath GIT_CONFIG_VALUE_0=x git commit -m x",
            ],
            allowed:
            [
                "git status", "ls -la", "git stash push -m \"x y\"", "git add docs/push.md", "git log --grep=push -n 5",
                "git commit -m \"do not git push here\"", "git commit -m 'never --no-verify or git push'", "git commit -am x",
                "git commit -m -n", "git commit -mnote", "git merge -n x", "git -C x commit -m x",
                "git commit -F - <<'EOF'\nDon't git push --no-verify here.\nEOF", "cat > notes.txt <<EOF\ngit push\nEOF",
                "git commit -m \"$(cat <<'EOF'\nDon't \"git push\" yet\nEOF\n)\"", "echo \"git push\"", "grep -rn \"git push\" docs",
                "# git push", "git status # then git push", "git config core.hooksPath", "git config --get core.hooksPath",
                "git config user.name \"a b\"", "cat <<EOF\nhow to git push\nEOF",
            ]);

        Guarded(scratch, tool: "PowerShell",
            refused:
            [
                "git push", "git -C 'C:\\a b' push", "& \"C:\\Program Files\\Git\\cmd\\git.exe\" push", "& { git push }",
                "iex 'git push'", "git status `\n; git push", "$m = @\"\n$(git push)\n\"@", "Write-Host \"a\"; git push",
                "pwsh -Command @'\ngit push\n'@", "$env:GIT_CONFIG_KEY_0 = 'core.hooksPath'; git commit -m x",
            ],
            allowed:
            [
                "git commit -m @'\ngit push --no-verify, don't\n'@", "git commit -m @\"\nthe git push\n\"@",
                "git commit -m 'it''s not a git push'", "<# git push #> git status", "git status 2>$null",
                "git log -1 --format=\"%H `\"git push`\"\"",
            ]);

        // Input that says nothing is let be.
        Judged(scratch, scratch.Main, "guard-git.ps1",
            [("not json", false), (string.Empty, false), ("{}", false), ("{\"tool_input\":{}}", false)]);
    }

    [Fact]
    public void Commits_wait_until_the_hook_is_set()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        scratch.Done(scratch.Main, "config", "--unset", "core.hooksPath");
        Guarded(scratch, refused: ["git commit -m x", "git -C ../other commit -m x"], allowed: ["git status"]);
        scratch.Done(scratch.Main, "config", "core.hooksPath", "elsewhere");
        Guarded(scratch, refused: ["git commit -m x"], allowed: []);
        scratch.Done(scratch.Main, "config", "core.hooksPath", ".githooks");
        Guarded(scratch, refused: [], allowed: ["git commit -m x"]);
    }

    [Fact]
    public void The_hook_can_run()
    {
        const string Hook = ".githooks/pre-commit";
        Assert.DoesNotContain("\r", File.ReadAllText(Path.Combine(Scripts.Root, Hook)));
        Assert.Contains("eol: lf", Scripts.Run(Scripts.Git, ["check-attr", "eol", "--", Hook]).Output);
        // Until the file is added there is nothing to look at; once it is, Linux runs it only when the index says it may.
        string indexed = Scripts.Run(Scripts.Git, ["ls-files", "-s", "--", Hook]).Output;
        Assert.True(indexed.Length == 0 || indexed.StartsWith("100755", StringComparison.Ordinal),
            $"Git will not run {Hook} on Linux: git update-index --chmod=+x {Hook}");
    }

    [Fact]
    public void A_session_is_held_for_its_own_feature_alone()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        string other = Path.Combine(scratch.Main, ".claude", "worktrees", "other");
        scratch.Done(scratch.Main, "worktree", "add", "-q", other, "-b", "feature/y", "main");
        // The main folder is held for nothing, a ledger that names its branch included.
        scratch.Write(scratch.Main, Probe, Ledger("review", "main"));
        scratch.Write(scratch.Tree, Probe, Ledger("review"));
        scratch.Write(other, Probe, Ledger("review"));

        string Stop(string cwd, bool again = false, string? agent = null, string? copy = null) => scratch.Script(copy ?? scratch.Main,
            "stop-ledger.ps1", Json(new { cwd, stop_hook_active = again, agent_id = agent }));

        Assert.Contains("\"block\"", Stop(scratch.Tree));
        Assert.Contains("\"block\"", Stop(Path.Combine(scratch.Tree, "docs"), copy: scratch.Tree));
        Assert.DoesNotContain("block", Stop(scratch.Main));
        Assert.DoesNotContain("block", Stop(other));
        Assert.DoesNotContain("block", Stop(scratch.Base));
        Assert.DoesNotContain("block", Stop(scratch.Tree, again: true));
        Assert.DoesNotContain("block", Stop(scratch.Tree, agent: "a1"));
        Assert.DoesNotContain("block", scratch.Script(scratch.Main, "stop-ledger.ps1", "not json"));

        scratch.Write(scratch.Tree, Probe, Ledger("building"));
        Assert.Contains("R1 one", Stop(scratch.Tree));
        scratch.Write(scratch.Tree, Probe, Ledger("done").Replace("[ ]", "[x]", StringComparison.Ordinal));
        Assert.Contains("without evidence", Stop(scratch.Tree));
        scratch.Write(scratch.Tree, Probe, Ledger("done").Replace("[ ] R1 one (A1)", "[x] R1 one (A1) — evidence: T", StringComparison.Ordinal));
        Assert.DoesNotContain("block", Stop(scratch.Tree));
    }

    [Fact]
    public void The_open_features_are_named_from_their_live_copies()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        scratch.Write(scratch.Main, Probe, Ledger("building"));
        scratch.Write(scratch.Tree, Probe, Ledger("review") + "- [ ] R2 two (A1)\n");

        string Prompt(string cwd) => scratch.Script(scratch.Main, "prompt-ledger.ps1", Json(new { cwd }));

        string there = Prompt(scratch.Tree);
        Assert.Contains($"{Probe} (review, 2 open, live in .claude/worktrees/feature) — this session's", there);
        Assert.DoesNotContain("this session's", Prompt(scratch.Main));

        scratch.Write(scratch.Main, Probe, Ledger("done"));
        Assert.Equal(string.Empty, Prompt(scratch.Main).Trim());
    }

    [Fact]
    public void The_copy_of_a_merged_branch_is_not_called_live()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        scratch.Write(scratch.Tree, Probe, Ledger("review") + "- [ ] R2 two (A1)\n");
        scratch.Setup(scratch.Tree);
        scratch.Done(scratch.Main, "merge", "-q", "--no-ff", "--no-edit", "feature/x");
        scratch.Write(scratch.Main, Probe, Ledger("review") + "- [ ] R2 two (A1)\n- [ ] R3 three (A1)\n");

        foreach (string cwd in new[] { scratch.Main, scratch.Tree })
        {
            string said = scratch.Script(scratch.Main, "prompt-ledger.ps1", Json(new { cwd }));
            Assert.Contains($"{Probe} (review, 3 open)", said);
            Assert.DoesNotContain("live in", said);
        }
    }

    [Fact]
    public void The_copy_in_a_worktree_just_cut_is_the_live_one()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        Scratch scratch = New();
        // Main moves on by the plan's commit; the branch has none of its own.
        scratch.Write(scratch.Main, Probe, Ledger("building"));
        scratch.Setup(scratch.Main);
        scratch.Write(scratch.Tree, Probe, Ledger("review") + "- [ ] R2 two (A1)\n");

        string said = scratch.Script(scratch.Main, "prompt-ledger.ps1", Json(new { cwd = scratch.Main }));
        Assert.Contains($"{Probe} (review, 2 open, live in .claude/worktrees/feature)", said);
    }

    public void Dispose()
    {
        foreach (Scratch scratch in _scratches)
        {
            scratch.Dispose();
        }
    }

    private Scratch New()
    {
        Scratch scratch = new();
        _scratches.Add(scratch);
        return scratch;
    }

    private static string Ledger(string status, string branch = "feature/x") =>
        $"# Probe\n\nstatus: {status}\nbranch: {branch}\n\n- A1 (2099-01-01) \"x\"\n- [ ] R1 one (A1)\n";

    private static string Json(object input) => JsonSerializer.Serialize(input);

    private static void Passes(Scripts.Answer answer, string what) =>
        Assert.True(answer.Code == 0, $"{what} is let through, but: {answer.Error}");

    private static void Refused(Scripts.Answer answer, string why, string what) =>
        Assert.True(answer.Code != 0 && answer.Error.Contains(why, StringComparison.Ordinal),
            $"{what} is refused, saying '{why}', but Git ended with {answer.Code}: {answer.Error}");

    private static void Guarded(Scratch scratch, string[] refused, string[] allowed, string tool = "Bash") =>
        Judged(scratch, scratch.Main, "guard-git.ps1",
        [
            .. refused.Select(command => (Command(tool, command), true)),
            .. allowed.Select(command => (Command(tool, command), false)),
        ]);

    private static string Command(string tool, string command) => Json(new { tool_name = tool, tool_input = new { command } });

    /// <summary>Runs a guard on each input, several at once as each is a process of its own, and names every wrong answer.</summary>
    private static void Judged(Scratch scratch, string copy, string script, IReadOnlyList<(string Input, bool Refused)> cases)
    {
        ConcurrentBag<string> wrong = [];
        Parallel.ForEach(cases, new ParallelOptions { MaxDegreeOfParallelism = 6 }, one =>
        {
            string answer = scratch.Script(copy, script, one.Input);
            if (answer.Contains("\"deny\"", StringComparison.Ordinal) != one.Refused)
            {
                wrong.Add($"{(one.Refused ? "let through" : "refused")}: {one.Input} {answer}");
            }
        });
        Assert.True(wrong.IsEmpty, $"{script}:{Environment.NewLine}{string.Join(Environment.NewLine, wrong)}");
    }

    private static void Executable(string file)
    {
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute);
        }
    }

    /// <summary>A repository of its own, in a folder with a space in its name: the hooks committed on <c>main</c>, and one
    /// worktree on <c>feature/x</c>. It reads no configuration of the machine's or the person's.</summary>
    private sealed class Scratch : IDisposable
    {
        private readonly Dictionary<string, string> _environment;

        public Scratch()
        {
            Base = Directory.CreateTempSubdirectory("nibbles hooks ").FullName;
            string config = Path.Combine(Base, "gitconfig");
            File.WriteAllText(config, string.Empty);
            _environment = new()
            {
                ["GIT_CONFIG_GLOBAL"] = config,
                ["GIT_CONFIG_NOSYSTEM"] = "1",
                ["GIT_CEILING_DIRECTORIES"] = Path.GetDirectoryName(Base)!,
            };
            Main = Path.Combine(Base, "main");
            Tree = Path.Combine(Main, ".claude", "worktrees", "feature");
            Init(Main);
            Write(Main, ".githooks/pre-commit", File.ReadAllText(Path.Combine(Scripts.Root, ".githooks", "pre-commit")));
            Executable(Path.Combine(Main, ".githooks", "pre-commit"));
            foreach (string script in Directory.GetFiles(Path.Combine(Scripts.Root, ".claude", "hooks"), "*.ps1"))
            {
                Write(Main, $".claude/hooks/{Path.GetFileName(script)}", File.ReadAllText(script));
            }
            Write(Main, ".gitignore", "ignored/\n.claude/worktrees/\n");
            Write(Main, "docs/STATUS.md", "status\n");
            Write(Main, "code.cs", "code\n");
            Setup(Main);
            Done(Main, "worktree", "add", "-q", Tree, "-b", "feature/x", "main");
        }

        public string Base { get; }

        public string Main { get; }

        public string Tree { get; }

        public void Init(string folder)
        {
            Done(Base, "init", "-q", "-b", "main", folder);
            Done(folder, "config", "user.name", "Scratch");
            Done(folder, "config", "user.email", "scratch@example.invalid");
            Done(folder, "config", "core.autocrlf", "false");
            Done(folder, "config", "core.hooksPath", ".githooks");
        }

        public void Write(string folder, string path, string text)
        {
            string file = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        public Scripts.Answer Git(string folder, params string[] arguments) =>
            Scripts.Run(Scripts.Git, arguments, folder: folder, environment: _environment);

        /// <summary>A Git command of the test's own arranging, which must succeed.</summary>
        public void Done(string folder, params string[] arguments)
        {
            Scripts.Answer answer = Git(folder, arguments);
            Assert.True(answer.Code == 0, $"git {string.Join(' ', arguments)}: {answer.Error}");
        }

        /// <summary>Stages everything and commits it, as the hook judges it.</summary>
        public Scripts.Answer Commit(string folder)
        {
            Done(folder, "add", "-A");
            return Git(folder, "commit", "-q", "-m", "x");
        }

        /// <summary>Commits what a case starts from, past the hook.</summary>
        public void Setup(string folder)
        {
            Done(folder, "add", "-A");
            Done(folder, "commit", "-q", "--no-verify", "-m", "setup");
        }

        /// <summary>Takes back what a refused commit left.</summary>
        public void Undo(string folder)
        {
            Done(folder, "reset", "-q", "--hard");
            Done(folder, "clean", "-q", "-f", "-d");
        }

        /// <summary>What a hook script of one work tree prints for an input.</summary>
        public string Script(string copy, string script, string input) =>
            Scripts.Run(Scripts.Pwsh!, ["-NoProfile", "-File", Path.Combine(copy, ".claude", "hooks", script)], input, copy, _environment).Output;

        public void Dispose()
        {
            // Git marks its objects read only, which Windows will not delete.
            foreach (string file in Directory.EnumerateFiles(Base, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }
            Directory.Delete(Base, true);
        }
    }
}

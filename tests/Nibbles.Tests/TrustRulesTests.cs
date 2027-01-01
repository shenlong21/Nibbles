using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Nibbles.Core.Lsp;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Trust;
using Xunit;

namespace Nibbles.Tests;

/// <summary>Git and the language servers are started only under a folder's trust. The types hold it: what starts one takes a
/// <see cref="TrustGrant"/>, which only <see cref="TrustedFolders"/> makes. These rules hold the types to that, and find what
/// would go round them: a program started from a new place, a grant or a list made elsewhere, Git looked up by another.</summary>
public sealed partial class TrustRulesTests
{
    private static string At(params string[] parts) => Path.Combine(["src", .. parts]);

    private static readonly string Programs = At("Nibbles.Core", "Programs") + Path.DirectorySeparatorChar;

    /// <summary>The files that may start a program, each with why no folder is run without trust by it. A new one says here
    /// what it asks first.</summary>
    private static readonly string[] MayStart =
    [
        // Under a grant, looked at for each command.
        At("Nibbles.Core", "SourceControl", "Git.cs"),
        // In Nibbles' own folder; a source that is a folder here takes that folder's grant.
        At("Nibbles.Core", "SourceControl", "GitClone.cs"),
        // Under a grant.
        At("Nibbles.Core", "Lsp", "LspSession.cs"),
        // Installs a server the person asked for, in Nibbles' own folder.
        At("Nibbles.Core", "Lsp", "LspServers.cs"),
        // Shows a file in the system's file manager, as the person asks.
        At("Nibbles.App", "Shell", "MainWindow.ContextMenus.cs"),
    ];

    /// <summary>The files that may look Git up.</summary>
    private static readonly string[] MayFindGit =
    [
        At("Nibbles.Core", "SourceControl", "Git.cs"),
        At("Nibbles.Core", "SourceControl", "GitClone.cs"),
        // Finds the Bash that is installed with Git, for a terminal; Git is not run.
        At("Nibbles.Core", "Scripts", "Shells.cs"),
    ];

    private static readonly string Keeper = At("Nibbles.Core", "Trust", "TrustedFolders.cs");

    /// <summary>The one list of the process is made here.</summary>
    private static readonly string Holder = At("Nibbles.App", "Windows", "WindowsController.cs");

    [Fact]
    public void Nothing_goes_round_the_trust_of_a_folder()
    {
        List<string> faults = [.. Sources().SelectMany(file => Faults(file.Name, file.Code).Select(fault => $"{file.Name}: {fault}"))];

        Assert.True(faults.Count == 0, "Git and language servers run only for a folder that is trusted (docs/features, \"Trusting a folder\"):"
            + Environment.NewLine + string.Join(Environment.NewLine, faults));
    }

    [Fact]
    public void Every_file_let_through_still_needs_it()
    {
        Dictionary<string, string> code = Sources().ToDictionary(file => file.Name, file => file.Code);

        Assert.All(MayStart, file => Assert.Matches(Starts(), code[file]));
        Assert.All(MayFindGit, file => Assert.Matches(FindsGit(), code[file]));
        Assert.Matches(MakesGrant(), code[Keeper]);
        Assert.Matches(MakesList(), code[Holder]);
    }

    [Fact]
    public void What_makes_a_Git_or_a_server_takes_a_grant()
    {
        string[] faults = [.. Ungranted(typeof(Git)), .. Ungranted(typeof(LspSession))];

        Assert.True(faults.Length == 0, "Each takes a TrustGrant, so that what forgets to ask does not compile: " + string.Join(", ", faults));
        // Git is made in no other way than by these; a session around streams starts nothing, which the rule on starting holds.
        Assert.All(typeof(Git).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance), made => Assert.Contains(made.GetParameters(), IsGrant));
        Assert.Contains(typeof(GitClone).GetMethod(nameof(GitClone.CloneAsync))!.GetParameters(),
            parameter => parameter is { ParameterType.Name: nameof(TrustedFolders), IsOptional: false });
    }

    [Fact]
    public void Only_the_keeper_makes_a_grant()
    {
        Assert.Empty(typeof(TrustGrant).GetConstructors());
        Assert.Throws<InvalidOperationException>(() => new TrustGrant(new object(), Path.GetTempPath(), null));
    }

    [Theory]
    [InlineData("await ChildProcesses.RunAsync(start, folder, ChildLimit.None);")]
    [InlineData("RunningChild server = ChildProcesses.Start(start, folder);")]
    [InlineData("ChildProcesses\n    .StartApart(start, folder);")]
    [InlineData("Func<ProcessStartInfo, string?, RunningChild> start = ChildProcesses.Start;")]
    [InlineData("using static Nibbles.Core.Programs.ChildProcesses;")]
    [InlineData("using Children = Nibbles.Core.Programs.ChildProcesses;")]
    [InlineData("ProcessFamily family = ProcessFamily.Start(start, out Process process);")]
    [InlineData("ProgramPaths.Find(\"git\", folder)")]
    [InlineData("ProgramPaths.Find( \"git.exe\", folder)")]
    [InlineData("Shells.Program(\"git\")")]
    [InlineData("new ProcessStartInfo(\"git\")")]
    [InlineData("start.FileName = \"git\";")]
    [InlineData("TrustGrant grant = new(seal, folder, null);")]
    [InlineData("new TrustGrant(seal, folder, null)")]
    [InlineData("new TrustedFolders(new KeptFile(file), () => home)")]
    [InlineData("TrustedFolders trust = new(new KeptFile(file), () => home);")]
    [InlineData("languageServers.StandIn = kind => session;")]
    [InlineData("new LspHub(trust) { StandIn = Make }")]
    public void The_rule_catches(string code) => Assert.NotEmpty(Faults(At("Nibbles.App", "A.cs"), code));

    [Theory]
    [InlineData("catch (ChildEndedException ended) when (ended.Why == ChildEnd.Cancelled)")]
    [InlineData("session.Start(); timer.Start();")]
    [InlineData("public const string Git = \"git\";")]
    [InlineData("TrustGrant? grant = trust.Look(at).Grant;")]
    [InlineData("TrustedFolders trust = owner.Trust;")]
    [InlineData("await Git.OpenAsync(grant, limits)")]
    [InlineData("session = StandIn?.Invoke(kind) ?? other;")]
    [InlineData("if (StandIn == null)")]
    public void The_rule_lets_through(string code) => Assert.Empty(Faults(At("Nibbles.App", "A.cs"), code));

    [Fact]
    public void The_rule_on_grants_reads_signatures() =>
        Assert.Equal([$"{nameof(Sample)}.{nameof(Sample.Made)}", $"{nameof(Sample)}.{nameof(Sample.OpenAsync)}", $"{nameof(Sample)}.{nameof(Sample.RunAsync)}"],
            Ungranted(typeof(Sample)).Order(StringComparer.Ordinal));

    /// <summary>Ways to make one with and without a grant.</summary>
    private sealed class Sample
    {
        public static Sample Made() => new();

        public static Task<Sample?> OpenAsync(string folder) => Task.FromResult<Sample?>(folder.Length > 0 ? new() : null);

        internal static Task RunAsync(string folder, TrustGrant? grant = null) => Task.FromResult((folder, grant));

        public static Task<Sample> StartAsync(TrustGrant grant) => Task.FromResult(grant.Top is null ? new Sample() : new());

        public static Task<bool> InstalledAsync(string folder) => Task.FromResult(folder.Length > 0);

        public static int Parse(string text) => text.Length;
    }

    /// <summary>The methods others can call that make one of a type, or do work that answers nothing, and do not insist on a
    /// grant.</summary>
    private static IEnumerable<string> Ungranted(Type type) => type
        .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly)
        .Where(method => !method.IsPrivate && !method.IsDefined(typeof(CompilerGeneratedAttribute))
            && (method.ReturnType == typeof(Task) || method.ReturnType == type || method.ReturnType.GetGenericArguments().Contains(type))
            && !method.GetParameters().Any(IsGrant))
        .Select(method => $"{type.Name}.{method.Name}");

    private static bool IsGrant(ParameterInfo parameter) => parameter.ParameterType == typeof(TrustGrant) && !parameter.IsOptional;

    private static IEnumerable<(string Name, string Code)> Sources() => RemoteRunRulesTests.Source()
        .Select(file => (Path.GetRelativePath(RemoteRunRulesTests.Root, file), RemoteRunRulesTests.CodeOf(file)));

    /// <summary>What a file's code (comments left out) does that only the files named above may.</summary>
    private static IEnumerable<string> Faults(string file, string code)
    {
        if (!file.StartsWith(Programs, StringComparison.Ordinal) && !MayStart.Contains(file) && Starts().IsMatch(code))
        {
            yield return "starts a program: take a TrustGrant if it works in a folder, and say in MayStart why it may";
        }
        if (!MayFindGit.Contains(file) && FindsGit().IsMatch(code))
        {
            yield return "looks Git up: it is run through Git and GitClone, which ask for the folder's trust";
        }
        if (file != Keeper && MakesGrant().IsMatch(code))
        {
            yield return "makes a TrustGrant: only TrustedFolders gives one";
        }
        if (file != Holder && MakesList().IsMatch(code))
        {
            yield return "makes a TrustedFolders: the process has one, WindowsController.Trust";
        }
        if (SetsStandIn().IsMatch(code))
        {
            yield return "sets LspHub.StandIn, which is for tests alone";
        }
    }

    [GeneratedRegex(@"\b(?:ChildProcesses|ProcessFamily)\s*\.\s*Start|\bChildProcesses\s*\.\s*Run|\busing\s+(?:static\s+|\w+\s*=\s*)[\w.]*\.(?:ChildProcesses|ProcessFamily)\b")]
    private static partial Regex Starts();

    [GeneratedRegex("""(?:\b(?:Find|Program|ProcessStartInfo|LaunchCommand)\s*\(|\bFileName\s*=)\s*"git(?:\.exe)?" """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex FindsGit();

    [GeneratedRegex(@"\bnew\s+TrustGrant\b|\bTrustGrant\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex MakesGrant();

    [GeneratedRegex(@"\bnew\s+TrustedFolders\b|\bTrustedFolders\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex MakesList();

    [GeneratedRegex(@"\bStandIn\s*=(?!=)")]
    private static partial Regex SetsStandIn();
}

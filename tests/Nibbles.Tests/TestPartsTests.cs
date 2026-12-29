using System.Security;
using Xunit;

namespace Nibbles.Tests;

/// <summary><c>scripts/test.ps1</c>, on written listings and results: every test runs in one part and only one, and the run
/// fails for whatever did not pass.</summary>
public sealed class TestPartsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nibbles-parts-").FullName;

    [Fact]
    public void Every_class_is_in_one_part()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        string[] window =
        [
            "Nibbles.Tests.Window.TabTests", "Nibbles.Tests.Window.MoreTabTests", "Nibbles.Tests.TabTests", "Nibbles.Tests.ThemeTests",
            "Nibbles.Tests.Window.ServerListTests", "Nibbles.Tests.RealServerTests", "Nibbles.Tests.SudoServerTests",
            "Nibbles.Tests.ANewClassNoOneAddedTests", "Nibbles.Tests.KeyTests", "Nibbles.Tests.MenuTests", "Nibbles.Tests.SiteTests",
            "Nibbles.Tests.Window.SearchTests",
        ];
        string listing = Listing([.. window.Select(name => name + ".Holds"), "Nibbles.UnitTests.PathsTests.Holds",
            "Nibbles.UnitTests.PathsTests.Holds(row: \"a (b).c\")", "Nibbles.Tests.Window.SearchTests.Finds"]);

        List<(string Part, List<string> Classes)> parts = Deal(listing, linux: false);
        // Nine for the window's assembly, more than run at once; the one with the most window tests starts first.
        Assert.Equal("unit", parts[0].Part);
        Assert.Equal(Enumerable.Range(1, 9).Select(at => $"window{at}"), parts.Skip(1).Select(part => part.Part).Order(StringComparer.Ordinal));
        Assert.Equal(["Nibbles.Tests.Window.SearchTests"], parts[1].Classes);
        Assert.Equal(["Nibbles.UnitTests.PathsTests"], parts[0].Classes);
        Assert.Equal(window.Order(StringComparer.Ordinal), parts.Skip(1).SelectMany(part => part.Classes).Order(StringComparer.Ordinal));

        parts = Deal(listing, linux: true);
        Assert.Equal("unit", parts[0].Part);
        Assert.Equal("servers, after the others", parts[^1].Part);
        Assert.Equal(["Nibbles.Tests.RealServerTests", "Nibbles.Tests.SudoServerTests", "Nibbles.Tests.Window.ServerListTests"],
            parts[^1].Classes.Order(StringComparer.Ordinal));
        Assert.Equal(window.Length + 1, parts.Sum(part => part.Classes.Count));
    }

    [Fact]
    public void A_run_fails_for_a_failed_a_missing_and_a_doubled_test()
    {
        if (Scripts.Pwsh is null)
        {
            return;
        }
        const string one = "Nibbles.UnitTests.OneTests.Holds";
        const string two = "Nibbles.Tests.TwoTests.Holds";
        const string rows = "Nibbles.Tests.TwoTests.Rows";
        // One row listed and two run, as a theory whose rows cannot be listed is; and two listed rows.
        string[] listed = [one, two, two + "(row: 2)", rows];

        Scripts.Answer all = Check(listed, ("unit", [(one, "Passed")]), ("window1", [(two, "Passed"), (two, "NotExecuted"), (rows, "Passed"), (rows, "Passed")]));
        Assert.True(all.Code == 0, all.Output + all.Error);
        Assert.Contains("Skipped:", all.Output);

        Fails(Check(listed, ("unit", [(one, "Failed")]), ("window1", [(two, "Passed"), (two, "Passed"), (rows, "Passed")])),
            "Failed:", one + " [unit]: broke here");
        Fails(Check(listed, ("window1", [(two, "Passed"), (two, "Passed"), (rows, "Passed")])), "Did not run:", one);
        Fails(Check(listed, ("unit", [(one, "Passed")]), ("window1", [(two, "Passed"), (rows, "Passed")])), "Did not run:", two);
        Fails(Check(listed, ("unit", [(one, "Passed")]), ("window1", [(two, "Passed"), (two, "Passed"), (rows, "Passed")]),
            ("window2", [(rows, "Passed")])), "Ran in more than one part:", rows + " (window1, window2)");

        // Everything has its result, and yet a part did not end well.
        (string, (string, string)[])[] good = [("unit", [(one, "Passed")]), ("window1", [(two, "Passed"), (two, "Passed"), (rows, "Passed")])];
        Fails(Check(listed, ("unit", "exit.txt", "timeout"), good), "Parts that crashed or hung:", "unit was ended for taking too long");
        Fails(Check(listed, ("window1", "exit.txt", "1"), good), "window1 ended with code 1");
        const string sequence = $"""<TestSequence><Test Name="{two}" Completed="False" /></TestSequence>""";
        Fails(Check(listed, ("window1", "Sequence_1.xml", sequence), good), "window1 crashed; running " + two);
        Fails(Check(listed, [("window1", "Sequence_1.xml", sequence), ("window1", "log.txt", "The hang timeout was reached.")], good),
            "window1 hung; running " + two);

        // A project the runner could not list, which it says with an exit code of 0: what is left passed, and is not all.
        Fails(Check([one], ("unit", [(one, "Passed")])), "No tests of Nibbles.Tests are listed");
        Fails(Check([two], ("window1", [(two, "Passed")])), "No tests of Nibbles.UnitTests are listed");
        Fails(Check([.. listed[..^1], rows + "\nException discovering tests from Nibbles.Tests"], good), "The tests could not all be listed");
    }

    public void Dispose() => Directory.Delete(_folder, true);

    private static void Fails(Scripts.Answer answer, params string[] said)
    {
        Assert.True(answer.Code == 1, "A run that is not whole passed.\n" + answer.Output + answer.Error);
        Assert.All(said, words => Assert.Contains(words, answer.Output));
    }

    private static string Listing(IEnumerable<string> tests) =>
        "VSTest version 1\nThe following Tests are available:\n" + string.Concat(tests.Select(test => $"    {test}\n"));

    private List<(string Part, List<string> Classes)> Deal(string listing, bool linux)
    {
        string file = Path.Combine(_folder, "listing.txt");
        File.WriteAllText(file, listing);
        Scripts.Answer answer = Run("-Deal", file, $"-Linux:${linux}");
        Assert.True(answer.Code == 0, answer.Output + answer.Error);
        List<(string Part, List<string> Classes)> parts = [];
        foreach (string line in answer.Output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("  ", StringComparison.Ordinal))
            {
                parts[^1].Classes.Add(line.Trim());
                continue;
            }
            // "name: n tests", and what is said of when it runs.
            string[] said = line.Split([':', ','], 3);
            parts.Add((said[0] + (said.Length > 2 ? "," + said[2] : string.Empty), []));
        }
        return parts;
    }

    private Scripts.Answer Check(string[] listed, params (string Part, (string Test, string Outcome)[] Results)[] parts) =>
        Check(listed, [], parts);

    private Scripts.Answer Check(string[] listed, (string Part, string File, string Text) left,
        (string Part, (string Test, string Outcome)[] Results)[] parts) => Check(listed, [left], parts);

    /// <summary>Writes a folder as a run leaves it, and has the script judge it.</summary>
    private Scripts.Answer Check(string[] listed, (string Part, string File, string Text)[] left,
        (string Part, (string Test, string Outcome)[] Results)[] parts)
    {
        string run = Directory.CreateDirectory(Path.Combine(_folder, Guid.NewGuid().ToString("N"))).FullName;
        File.WriteAllText(Path.Combine(run, "list.txt"), Listing(listed));
        foreach ((string part, (string Test, string Outcome)[] results) in parts)
        {
            string folder = Directory.CreateDirectory(Path.Combine(run, part)).FullName;
            File.WriteAllText(Path.Combine(folder, "results.trx"), Trx(results));
        }
        foreach ((string part, string file, string text) in left)
        {
            File.WriteAllText(Path.Combine(run, part, file), text);
        }
        return Run("-Check", run);
    }

    private static string Trx((string Test, string Outcome)[] results)
    {
        IEnumerable<string> ran = results.Select((result, at) => $"""<UnitTestResult testId="{at}" testName="{SecurityElement.Escape(result.Test)}" outcome="{result.Outcome}">"""
            + (result.Outcome == "Failed" ? "<Output><ErrorInfo><Message>broke here\nand on a second line</Message></ErrorInfo></Output>" : string.Empty)
            + "</UnitTestResult>");
        IEnumerable<string> defined = results.Select((result, at) =>
        {
            int dot = result.Test.LastIndexOf('.');
            return $"""<UnitTest id="{at}"><TestMethod className="{result.Test[..dot]}" name="{result.Test[(dot + 1)..]}" /></UnitTest>""";
        });
        return $"""<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Results>{string.Concat(ran)}</Results><TestDefinitions>{string.Concat(defined)}</TestDefinitions></TestRun>""";
    }

    private static Scripts.Answer Run(params string[] arguments) =>
        Scripts.Run(Scripts.Pwsh!, ["-NoProfile", "-File", Path.Combine(Scripts.Root, "scripts", "test.ps1"), .. arguments]);
}

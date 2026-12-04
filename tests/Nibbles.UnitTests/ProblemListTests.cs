using Xunit;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

public sealed class ProblemListTests
{
    private const string A = @"C:\work\a.ps1";
    private const string B = @"C:\work\b.json";

    private static ProblemList TwoFiles()
    {
        ProblemList list = new();
        list.Set(A, [new(9, 1, 1, Severity.Warning, "unused variable", "PSScriptAnalyzer"), new(3, 5, 1, Severity.Error, "missing brace"),
            new(1, 1, 1, Severity.Hint, "could be shorter")]);
        list.Set(B, [new(2, 4, 1, Severity.Error, "trailing comma", "JSON")]);
        return list;
    }

    [Fact]
    public void AFilesProblemsAreErrorsFirstThenByLine()
    {
        IReadOnlyList<ProblemRow> rows = TwoFiles().Rows(ProblemScope.CurrentFile, A, ProblemFilter.Default with { Hints = true });
        Assert.Equal(["missing brace", "unused variable", "could be shorter"], rows.Select(r => r.Problem!.Message));
        Assert.DoesNotContain(rows, r => r.IsFile);
    }

    [Fact]
    public void OpenFilesHaveAFileRowWithItsShownCountOverItsProblems()
    {
        IReadOnlyList<ProblemRow> rows = TwoFiles().Rows(ProblemScope.OpenFiles, A, ProblemFilter.Default);
        Assert.Equal([true, false, false, true, false], rows.Select(r => r.IsFile));
        Assert.Equal(2, rows[0].Count);
        Assert.Equal(B, rows[3].Path);
    }

    [Fact]
    public void HintsAreCountedButHiddenAtFirst()
    {
        ProblemList list = TwoFiles();
        Assert.Equal(new ProblemCounts(1, 1, 1), list.Counts(ProblemScope.CurrentFile, A));
        Assert.DoesNotContain(list.Rows(ProblemScope.CurrentFile, A, ProblemFilter.Default), r => r.Problem?.Severity == Severity.Hint);
    }

    [Fact]
    public void TheTextFiltersByMessageSourceOrFileName()
    {
        ProblemList list = TwoFiles();
        Assert.Single(list.Rows(ProblemScope.CurrentFile, A, ProblemFilter.Default with { Text = "analyzer" }));
        IReadOnlyList<ProblemRow> byName = list.Rows(ProblemScope.OpenFiles, null, ProblemFilter.Default with { Text = "b.json" });
        Assert.Equal(2, byName.Count);
    }

    [Fact]
    public void AFileWithNoProblemsLeftLeavesTheList()
    {
        ProblemList list = TwoFiles();
        int changes = 0;
        list.Changed += () => changes++;
        list.Set(B, []);
        list.Remove(A);
        Assert.Equal(2, changes);
        Assert.Empty(list.Rows(ProblemScope.OpenFiles, null, ProblemFilter.Default));
        Assert.Equal(0, list.Counts(ProblemScope.OpenFiles, null).Serious);
    }

    [Fact]
    public void TheCurrentFileWithNoProblemsHasAnEmptyList() =>
        Assert.Empty(TwoFiles().Rows(ProblemScope.CurrentFile, @"C:\work\c.md", ProblemFilter.Default));
}

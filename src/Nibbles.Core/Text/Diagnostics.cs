namespace Nibbles.Core.Text;

/// <summary>How serious a diagnostic is: told apart in the editor by the shape of its underline as well as its colour.</summary>
public enum Severity
{
    Error,
    Warning,
    Hint,
}

/// <summary>Something wrong, or worth saying, about a stretch of a text: where it is (counted from one), how serious it is
/// and what it says. What the editor underlines, marks on its scrollbar and tells on hover; a language server's
/// diagnostics are turned into these too.</summary>
public sealed record Diagnostic(int Line, int Column, int Length, Severity Severity, string Message, string? Source = null)
{
    /// <summary>The name or number the source gives this kind of problem (<c>PSUseApprovedVerbs</c>, <c>513</c>).</summary>
    public string? Code { get; init; }

    /// <summary>What said it, as VS Code writes it after a message: the source with its code, <c>yaml-schema(513)</c>.</summary>
    public string? Origin => (Source, Code) switch
    {
        ({ Length: > 0 } source, { Length: > 0 } code) => $"{source}({code})",
        ({ Length: > 0 } source, _) => source,
        (_, { Length: > 0 } code) => code,
        _ => null,
    };
}

public static class Diagnostics
{
    /// <summary>The diagnostics of a JSON text: its one mistake, underlined from where it goes wrong to the line's end.</summary>
    public static IReadOnlyList<Diagnostic> FromJson(JsonProblem? problem, string text)
    {
        if (problem is null)
        {
            return [];
        }
        string[] lines = text.Split('\n');
        int length = problem.Line >= 1 && problem.Line <= lines.Length
            ? lines[problem.Line - 1].TrimEnd('\r').Length - (problem.Column - 1)
            : 1;
        return [new Diagnostic(problem.Line, problem.Column, Math.Max(1, length), Severity.Error, problem.Message, "JSON")];
    }

    /// <summary>The most serious of a set, or null for none.</summary>
    public static Severity? Worst(IEnumerable<Diagnostic> diagnostics) =>
        diagnostics.Select(d => (Severity?)d.Severity).Min();
}

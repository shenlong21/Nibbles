namespace Nibbles.Core.Text;

/// <summary>Which of Problems' lists: the file in front's, or every open file's.</summary>
public enum ProblemScope
{
    CurrentFile,
    OpenFiles,
}

/// <summary>What Problems shows of a list's problems, as Passenger's: those of the severities left on whose message, source
/// or file name holds the text, ignoring case. A list starts with errors and warnings; hints (a server's suggestions, which
/// the editor marks where they are) are counted but hidden.</summary>
public sealed record ProblemFilter(bool Errors = true, bool Warnings = true, bool Hints = false, string Text = "")
{
    /// <summary>Errors and warnings, as a window starts.</summary>
    public static readonly ProblemFilter Default = new();

    /// <summary>Whether problems of a severity are shown.</summary>
    public bool Shows(Severity severity) => severity switch
    {
        Severity.Error => Errors,
        Severity.Warning => Warnings,
        _ => Hints,
    };

    /// <summary>The filter with a severity shown or hidden.</summary>
    public ProblemFilter Showing(Severity severity, bool shown) => severity switch
    {
        Severity.Error => this with { Errors = shown },
        Severity.Warning => this with { Warnings = shown },
        _ => this with { Hints = shown },
    };

    /// <summary>Whether a file's problem is shown.</summary>
    public bool Passes(string path, Diagnostic problem) => Shows(problem.Severity) && Holds(path, problem);

    /// <summary>Whether a problem's message, source or file name holds the text, whatever its severity.</summary>
    public bool Holds(string path, Diagnostic problem) =>
        Text.Length == 0
        || problem.Message.Contains(Text, StringComparison.OrdinalIgnoreCase)
        || problem.Source?.Contains(Text, StringComparison.OrdinalIgnoreCase) == true
        || Path.GetFileName(path.AsSpan()).Contains(Text, StringComparison.OrdinalIgnoreCase);
}

/// <summary>A row of Problems: a file with how many of its problems are shown (<see cref="Problem"/> null), or one of its
/// problems, <see cref="Under"/> its file's row where the list has one.</summary>
public sealed record ProblemRow(string Path, Diagnostic? Problem, int Count = 0, bool Under = false)
{
    public bool IsFile => Problem is null;
}

/// <summary>How many problems of each severity a list holds.</summary>
public readonly record struct ProblemCounts(int Errors, int Warnings, int Hints)
{
    /// <summary>The errors and warnings: what a list's title and the status bar count.</summary>
    public int Serious => Errors + Warnings;

    public int Of(Severity severity) => severity switch
    {
        Severity.Error => Errors,
        Severity.Warning => Warnings,
        _ => Hints,
    };
}

/// <summary>The problems of every open file, as the files' language servers and checks last said them: what the Problems
/// window lists and the status bar counts. A file is listed while it is open and has problems, in the order it was first
/// given some; its problems errors first, then by where they are.</summary>
public sealed class ProblemList
{
    private readonly List<string> order = [];
    private readonly Dictionary<string, IReadOnlyList<Diagnostic>> files = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Raised when a file's problems change, or a file goes.</summary>
    public event Action? Changed;

    /// <summary>A file's problems, as they now are; none takes it off the list.</summary>
    public void Set(string path, IReadOnlyList<Diagnostic> problems)
    {
        if (problems.Count == 0)
        {
            Remove(path);
            return;
        }
        if (!files.ContainsKey(path))
        {
            order.Add(path);
        }
        files[path] = [.. problems.OrderBy(p => p.Severity).ThenBy(p => p.Line).ThenBy(p => p.Column)];
        Changed?.Invoke();
    }

    /// <summary>Takes a file off the list (it was closed).</summary>
    public void Remove(string path)
    {
        if (files.Remove(path))
        {
            order.RemoveAll(each => string.Equals(each, path, StringComparison.OrdinalIgnoreCase));
            Changed?.Invoke();
        }
    }

    /// <summary>The files with problems, in the order they were first given some.</summary>
    public IReadOnlyList<string> Paths => order;

    /// <summary>A file's problems, none where it has none.</summary>
    public IReadOnlyList<Diagnostic> Of(string path) => files.TryGetValue(path, out IReadOnlyList<Diagnostic>? found) ? found : [];

    /// <summary>The rows a list shows through a filter: the current file's problems alone, or each open file with its
    /// problems under it. A file none of whose problems pass is left out.</summary>
    public IReadOnlyList<ProblemRow> Rows(ProblemScope scope, string? current, ProblemFilter filter)
    {
        List<ProblemRow> rows = [];
        foreach (string path in Listed(scope, current))
        {
            List<Diagnostic> shown = [.. files[path].Where(problem => filter.Passes(path, problem))];
            if (shown.Count == 0)
            {
                continue;
            }
            if (scope == ProblemScope.OpenFiles)
            {
                rows.Add(new ProblemRow(path, null, shown.Count));
            }
            rows.AddRange(shown.Select(problem => new ProblemRow(path, problem, Under: scope == ProblemScope.OpenFiles)));
        }
        return rows;
    }

    /// <summary>How many problems of each severity a list holds, whatever the filter.</summary>
    public ProblemCounts Counts(ProblemScope scope, string? current)
    {
        int errors = 0, warnings = 0, hints = 0;
        foreach (Diagnostic problem in Listed(scope, current).SelectMany(path => files[path]))
        {
            switch (problem.Severity)
            {
                case Severity.Error:
                    errors++;
                    break;
                case Severity.Warning:
                    warnings++;
                    break;
                default:
                    hints++;
                    break;
            }
        }
        return new ProblemCounts(errors, warnings, hints);
    }

    private IEnumerable<string> Listed(ProblemScope scope, string? current) =>
        scope == ProblemScope.OpenFiles ? order
        : current is not null && files.ContainsKey(current) ? [current]
        : [];
}

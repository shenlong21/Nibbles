using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Problems;

/// <summary>Problems: the open files' problems gathered as their language servers and checks say them (a
/// <see cref="ProblemList"/>), the list the <see cref="ProblemsView"/> shows through its filter, going to a problem, and the
/// status bar's count of the current file's.</summary>
internal sealed class ProblemsController
{
    private readonly IProblemsHost host;
    private readonly ProblemsView view;
    private readonly StatusItem status;
    private readonly ProblemList list = new();
    private ProblemScope scope = ProblemScope.OpenFiles;
    private ProblemFilter filter = ProblemFilter.Default;

    public ProblemsController(IProblemsHost host, ProblemsView view, StatusItem status)
    {
        this.host = host;
        this.view = view;
        this.status = status;
        list.Changed += Show;
        view.ScopeChosen += chosen =>
        {
            scope = chosen;
            Show();
        };
        view.SeverityShown += (severity, shown) =>
        {
            filter = filter.Showing(severity, shown);
            Show();
        };
        view.TextChanged += text =>
        {
            filter = filter with { Text = text };
            Show();
        };
        view.ProblemChosen += GoTo;
        view.CopyRequested += host.Copy;
        view.HideRequested += () => host.ShowPanel(false);
    }

    /// <summary>Follows an editor's problems from when it opens.</summary>
    public void Watch(EditorTab tab)
    {
        tab.ProblemsChanged += () =>
        {
            if (host.OpenEditors.Contains(tab))
            {
                list.Set(tab.Path, tab.Problems);
            }
        };
        list.Set(tab.Path, tab.Problems);
    }

    /// <summary>The tabs changed (one closed, another in front): a closed file's problems leave, and the current file's
    /// list and count follow the one in front.</summary>
    public void Follow()
    {
        HashSet<string> open = new(host.OpenEditors.Select(tab => tab.Path), Paths.Comparer);
        foreach (string gone in list.Paths.Where(path => !open.Contains(path)).ToList())
        {
            list.Remove(gone);
        }
        Show();
    }

    /// <summary>The status bar's count clicked: the current file's problems in view.</summary>
    public void ShowCurrent()
    {
        scope = ProblemScope.CurrentFile;
        host.ShowPanel(true);
        Show();
    }

    /// <summary>Goes to the current file's next problem after the caret (or the previous before it), round from the end to
    /// the start, and tells it in a card there.</summary>
    public void Step(int by)
    {
        if (host.Current is not { } tab)
        {
            return;
        }
        List<Diagnostic> found = [.. tab.Problems.OrderBy(problem => problem.Line).ThenBy(problem => problem.Column)];
        if (found.Count == 0)
        {
            host.Say("No problems have been found in this file.");
            return;
        }
        (int Line, int Column) caret = (tab.Editor.CaretPosition.Line + 1, tab.Editor.CaretPosition.Column + 1);
        Diagnostic next = by > 0
            ? found.FirstOrDefault(problem => (problem.Line, problem.Column).CompareTo(caret) > 0) ?? found[0]
            : found.LastOrDefault(problem => (problem.Line, problem.Column).CompareTo(caret) < 0) ?? found[^1];
        // The caret goes to its start, with nothing selected, so that the next press goes on from there.
        tab.Go(next.Line, next.Column, 0);
        tab.Hover.ShowAtCaret();
        host.Say(next.Message);
    }

    /// <summary>Problems has come into view: the list takes the keys.</summary>
    public void Opened() => view.FocusList();

    private void GoTo(ProblemRow row)
    {
        if (row.Problem is { } problem)
        {
            host.OpenAt(row.Path, problem.Line, problem.Column, problem.Length);
        }
    }

    private void Show()
    {
        view.Folder = host.Folder;
        string? current = host.Current?.Path;
        ProblemCounts file = list.Counts(ProblemScope.CurrentFile, current);
        ProblemCounts open = list.Counts(ProblemScope.OpenFiles, current);
        IReadOnlyList<ProblemRow> rows = list.Rows(scope, current, filter);
        view.Show(scope, rows, file, open, filter, EmptyText(scope == ProblemScope.CurrentFile ? file : open, current));
        status.Text = file.Serious == 0 ? null : Counted(file);
    }

    private string EmptyText(ProblemCounts counts, string? current) =>
        scope == ProblemScope.CurrentFile && current is null ? "No file is open."
        : counts.Errors + counts.Warnings + counts.Hints > 0 ? "No problems match the filter."
        : scope == ProblemScope.CurrentFile ? "No problems have been found in this file."
        : "No problems have been found in the open files.";

    private static string Counted(ProblemCounts counts) =>
        (counts.Errors, counts.Warnings) switch
        {
            (0, var warnings) => Plural(warnings, "warning"),
            (var errors, 0) => Plural(errors, "error"),
            (var errors, var warnings) => $"{Plural(errors, "error")}, {Plural(warnings, "warning")}",
        };

    private static string Plural(int count, string name) => count == 1 ? $"1 {name}" : $"{count} {name}s";
}

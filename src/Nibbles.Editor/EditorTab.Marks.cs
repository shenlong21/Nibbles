using Nibbles.Core.SourceControl;
using Nibbles.Core.Text;
using Passenger.Core;
using Passenger.Text;

namespace Nibbles.Editor;

/// <summary>The marks of the lines that differ from what is staged. Once the staged lines are known the text is compared with
/// them at each edit, off the window's thread; Git is asked again only for the staged lines.</summary>
public sealed partial class EditorTab
{
    private StagedText? staged;
    private bool comparing;
    private bool compareAgain;

    /// <summary>The text as the file on disk holds it, as Git would read it too; null while they differ: with edits not
    /// yet saved, a file shown otherwise than it is or on a server, and one in an encoding Git takes for no text.</summary>
    public string? SavedText => IsRemote || Dirty || large != LargeMode.None || file.Encoding.GetByteCount("a") > 1 ? null : Editor.Text;

    /// <summary>Whether the marks follow the typing: the staged lines are known.</summary>
    public bool FollowsStaged => staged is not null;

    /// <summary>Marks the lines that differ from the staged ones, now and at each edit.</summary>
    public void MarkAgainst(StagedText lines)
    {
        staged = lines;
        Compare();
    }

    /// <summary>Shows in the gutter what Git itself said differs, which no edit changes: where the staged lines cannot be known.</summary>
    public void Mark(IReadOnlyList<ChangeHunk> hunks)
    {
        staged = null;
        Show(hunks);
    }

    /// <summary>What differs between a text and the staged lines.</summary>
    public static IReadOnlyList<ChangeHunk> Hunks(StagedText staged, string text) =>
        [.. LineDiff.Hunks(staged.Lines, staged.LinesOf(text)).Select(hunk => staged.Hunk(hunk.OldStart, hunk.OldCount, hunk.NewStart, hunk.NewCount))];

    private void Compare()
    {
        if (staged is null)
        {
            return;
        }
        if (comparing)
        {
            compareAgain = true;
            return;
        }
        UnawaitedWork.Observe(CompareAsync());
    }

    private async Task CompareAsync()
    {
        comparing = true;
        try
        {
            do
            {
                compareAgain = false;
                if (staged is not { } lines)
                {
                    return;
                }
                TextSnapshot text = Editor.Document.Snapshot;
                IReadOnlyList<ChangeHunk> hunks = await Task.Run(() => Hunks(lines, text.ToString()));
                // An edit made meanwhile has carried the marks shown along with their lines: they stand until its own are known.
                if (ReferenceEquals(lines, staged) && ReferenceEquals(text, Editor.Document.Snapshot))
                {
                    Show(hunks);
                }
            }
            while (compareAgain);
        }
        finally
        {
            comparing = false;
        }
    }

    private void Show(IReadOnlyList<ChangeHunk> hunks)
    {
        List<Passenger.Text.ChangeMark> marks = [.. hunks.Select(hunk => hunk.Mark).Select(mark => mark.Kind == MarkKind.Deleted
            // A mark of no lines is a rule between two: after the line it names, or before the first.
            ? new Passenger.Text.ChangeMark(mark.First, 0, ChangeMarkKind.Deleted)
            : new Passenger.Text.ChangeMark(mark.First - 1, mark.Count, mark.Kind == MarkKind.Added ? ChangeMarkKind.Added : ChangeMarkKind.Modified))];
        // Most keys change no mark, and then nothing is drawn for them.
        if (!marks.SequenceEqual(Editor.ChangeMarks))
        {
            Editor.SetChangeMarks(marks);
        }
    }
}

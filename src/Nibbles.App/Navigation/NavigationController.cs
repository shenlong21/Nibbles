using Avalonia;
using Avalonia.Threading;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Passenger.Editor;
using Passenger.Text;

namespace Nibbles.App.Navigation;

/// <summary>Back and Forward through where the person has been: told of each jump and each file shown.</summary>
internal sealed class NavigationController(INavigationHost host)
{
    private readonly PlaceHistory history = new();
    private EditorTab? shown;
    private bool moving;

    /// <summary>Raised when where Back or Forward can go may have changed, for the buttons that show it.</summary>
    public event Action? Changed;

    public bool CanGoBack => history.CanGoBack;

    public bool CanGoForward => history.CanGoForward;

    private Place? Here => host.ActiveEditor is { } tab ? Of(tab) : null;

    /// <summary>The tab in front was shown: a file left for it is remembered.</summary>
    public void Shown(EditorTab? tab)
    {
        if (tab is null || tab == shown)
        {
            return;
        }
        if (shown is not null && !moving)
        {
            history.Switched(Of(shown));
        }
        shown = tab;
        Changed?.Invoke();
    }

    /// <summary>Does a jump (to a match, a definition, a line), remembering where it was made from.</summary>
    public void Jump(Action go)
    {
        Place? from = Here;
        Move(go);
        if (from is not null)
        {
            history.Left(from);
        }
        Changed?.Invoke();
    }

    /// <summary>A file's path changed while it was open: the places in it follow.</summary>
    public void Moved(string from, string to) => history.Moved(from, to);

    public void Back() => Go(history.Back(Here, File.Exists));

    public void Forward() => Go(history.Forward(Here, File.Exists));

    /// <summary>Keeps the places where this editor's text is changed, for <see cref="LastEdit"/>.</summary>
    public void Watch(EditorTab tab) => tab.Editor.Document.Changed += (_, changed) =>
    {
        // A file read (opened, reloaded) is not an edit: the tab holds text the file does not only once it is changed.
        if (!moving && tab.IsDirty && changed.Edits.Count > 0)
        {
            // The caret is not yet moved when the text changes: the place is where the change ends, in the new text.
            TextEdit first = changed.Edits[0];
            TextPosition at = changed.After.GetPosition(Math.Min(first.Start + first.Text.Length, changed.After.Length));
            history.Edited(new Place(tab.Path, at.Line + 1, at.Column + 1));
        }
    };

    /// <summary>Goes back to where the text was last changed, across files; again, to the change before it. A jump that Back
    /// returns from, and not itself an edit.</summary>
    public void LastEdit()
    {
        if (history.LastEdit(Here, File.Exists) is not { } place)
        {
            host.Say(NavigationWords.NoEarlierEdit);
            return;
        }
        Jump(() => host.GoTo(place));
    }

    /// <summary>Asks for a line (and column) in a popup under the title bar, the caret following what is typed. Enter keeps
    /// the place, as a jump that Back returns from; Escape puts the caret, the selection and the view back.</summary>
    public void GoToLine()
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        CodeEditor editor = tab.Editor;
        Place start = Of(tab);
        SelectionSet selections = editor.Selections;
        Vector scrolled = editor.ScrollOffset;
        int lines = editor.Document.Snapshot.LineCount;
        AskPopup popup = new(NavigationWords.GoToLineTitle, NavigationWords.GoToLinePlaceholder,
            NavigationWords.GoToLineHint(start.Line, lines));
        void Restore()
        {
            editor.Selections = selections;
            editor.ScrollTo(scrolled);
        }
        popup.Typed += typed =>
        {
            if (LinePlace.Typed(typed) is var (line, column))
            {
                Show(editor, line ?? start.Line, column);
                popup.Hint = NavigationWords.GoToLineHint(editor.CaretPosition.Line + 1, lines);
            }
            else if (string.IsNullOrWhiteSpace(typed))
            {
                Restore();
                popup.Hint = NavigationWords.GoToLineHint(start.Line, lines);
            }
        };
        popup.Chosen += typed =>
        {
            if (LinePlace.Typed(typed) is null)
            {
                Restore();
            }
            else
            {
                history.Left(start);
                Changed?.Invoke();
            }
            host.ClosePopup();
            tab.Focus();
        };
        popup.GaveUp += Restore;
        host.ShowPopup(popup);
        // Once the popup is in the window, which can take the keys.
        Dispatcher.UIThread.Post(popup.FocusField);
    }

    /// <summary>Puts the caret at a line and column (from one), kept inside the text, without taking the keys from the popup
    /// that asked for it.</summary>
    private static void Show(CodeEditor editor, int line, int column)
    {
        TextSnapshot text = editor.Document.Snapshot;
        LineSpan target = text.GetLine(Math.Clamp(line, 1, text.LineCount) - 1);
        editor.GoTo(text.GetPosition(target.Start + Math.Clamp(column - 1, 0, target.Length)));
    }

    private void Go(Place? place)
    {
        if (place is not null)
        {
            Move(() => host.GoTo(place));
        }
        Changed?.Invoke();
    }

    private void Move(Action go)
    {
        bool was = moving;
        moving = true;
        try
        {
            go();
        }
        finally
        {
            moving = was;
        }
    }

    private static Place Of(EditorTab tab) => new(tab.Path, tab.Editor.CaretPosition.Line + 1, tab.Editor.CaretPosition.Column + 1);
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Terminal;
using Nibbles.Core.Remote;

namespace Nibbles.App.Terminals;

/// <summary>What the settings give every terminal: its text size, its cursor's shape and whether a selection is copied.</summary>
internal readonly record struct TerminalLook(double Size, CursorShape Cursor, bool CopyOnSelection);

/// <summary>A running terminal: its shell, its view, and what it is. It lives in the bottom panel or in the editor's
/// tab bar, and moves between them without its shell noticing.</summary>
internal sealed class TerminalHandle
{
    public TerminalHandle(string title, string? runKey, TerminalLook look)
    {
        Title = title;
        RunKey = runKey;
        Session = new TerminalSession();
        View = new TerminalView { Session = Session, CursorBlinking = true };
        Follow(look);
        View[!TerminalView.FontFamilyProperty] = View.GetResourceObservable(ResourceKeys.TerminalFont).ToBinding();
        TerminalFindBar find = new(View);
        View.FindRequested += (_, _) => find.Open();
        Surface = new Panel { Children = { View, find } };
        Session.Exited += (_, code) =>
        {
            // A shell the user left goes with its tab; a failure or a run stays to be read.
            if (CloseOnExit && code == 0)
            {
                CloseRequested?.Invoke();
            }
            else
            {
                Session.Say($"\r\n[process exited with code {code}]\r\n");
            }
        };
    }

    public string Title { get; }

    /// <summary>For a script's terminal, the script: running it again takes the terminal over.</summary>
    public string? RunKey { get; }

    public TerminalSession Session { get; }

    public TerminalView View { get; }

    /// <summary>The view with its find bar over it: what is shown wherever the terminal is.</summary>
    public Panel Surface { get; }

    /// <summary>The server this terminal is logged in to, if it is one's.</summary>
    public Connection? Server { get; set; }

    /// <summary>For the terminal the Server Explorer opens, the id of its connection: found again to be typed into. A
    /// Connections terminal leaves it unset and is never typed into.</summary>
    public Guid? ServerTerminalOf { get; set; }

    /// <summary>What answers ssh's questions while the terminal lives.</summary>
    public IDisposable? Helper { get; set; }

    public bool CloseOnExit { get; set; }

    /// <summary>Set by whatever shows the terminal: closes its tab.</summary>
    public Action? CloseRequested { get; set; }

    /// <summary>Ends the shell. It never comes back to the window's thread, so that may wait for it.</summary>
    public Task EndAsync()
    {
        Helper?.Dispose();
        return Session.DisposeAsync().AsTask();
    }

    /// <summary>Takes the size, cursor and copy on selection the settings hold.</summary>
    public void Follow(TerminalLook look)
    {
        View.FontSize = look.Size;
        View.CursorStyle = look.Cursor;
        View.CopyOnSelection = look.CopyOnSelection;
    }

    public void Focus() => Dispatcher.UIThread.Post(() => View.Focus());
}

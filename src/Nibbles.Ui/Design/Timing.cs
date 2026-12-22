namespace Nibbles.Ui;

/// <summary>How long the interface waits before it acts, so that like things feel alike: a hover card, a notice.</summary>
public static class Timing
{
    /// <summary>The pointer rests this long on a word before its card shows.</summary>
    public static readonly TimeSpan HoverRest = TimeSpan.FromMilliseconds(450);

    /// <summary>The pointer leaves a card, or the word it is of, this long before the card goes: time to reach it.</summary>
    public static readonly TimeSpan HoverLeave = TimeSpan.FromMilliseconds(300);

    /// <summary>How long after the last key an edited file is written.</summary>
    public static readonly TimeSpan Autosave = TimeSpan.FromMilliseconds(800);

    /// <summary>How long after the last key a search runs (Find in Files).</summary>
    public static readonly TimeSpan Typing = TimeSpan.FromMilliseconds(250);

    /// <summary>How long before a language server that answered with nothing, just after taking a file, is asked again.</summary>
    public static readonly TimeSpan AskAgain = TimeSpan.FromSeconds(1);

    /// <summary>How long a working ring takes to turn once.</summary>
    public static readonly TimeSpan Turn = TimeSpan.FromSeconds(1);

    /// <summary>How long a side panel or folder takes to slide open or shut.</summary>
    public static readonly TimeSpan Slide = TimeSpan.FromMilliseconds(180);

    /// <summary>How long a button says what it did ("Copied") before it says what it does again.</summary>
    public static readonly TimeSpan Confirmed = TimeSpan.FromMilliseconds(1500);

    /// <summary>The longest the window waits, as it closes, for stopped transfers to take their temporary files off a server.</summary>
    public static readonly TimeSpan CleanUp = TimeSpan.FromSeconds(5);

    /// <summary>The least time between two redraws of a running transfer's progress, so a fast one does not flood the window.</summary>
    public static readonly TimeSpan ProgressShown = TimeSpan.FromMilliseconds(200);
}

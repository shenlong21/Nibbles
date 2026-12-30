using Avalonia.Input;
using Nibbles.Core.Features;

namespace Nibbles.App.Shell;

/// <summary>A command of the window, declared once (<see cref="MainWindow"/>'s Actions): its name, the keys that run it (from
/// <see cref="Shortcuts"/>), what it does and when it can. The menu shows it (greyed while it cannot run, ticked while it is
/// on), the command palette lists it while it can run, and the window hears its keys; a tip names its keys.</summary>
internal sealed class AppAction(string name, string? keys, Action run)
{
    private readonly Func<bool> can = () => true;
    private KeyChord? chord;
    private KeyGesture? also;
    private readonly string? why;

    /// <summary>Its name as the menu, the palette and the tips show it now: <see cref="Named"/>'s where it has one.</summary>
    public string Name => Named?.Invoke() ?? name;

    /// <summary>A name that follows what is in front, where the fixed one would promise what cannot be done there ("Run
    /// Script", not "Run Script or Selection", for a file on a server). The menus and the palette are made as they open, so
    /// each shows the name of that moment. Null from it is the fixed name.</summary>
    public Func<string?>? Named { get; init; }

    public string? Keys { get; } = keys;

    /// <summary>The feature it belongs to, if that can be turned off; with it off the command is in no menu and no palette,
    /// hears no keys, and does nothing whatever still asks for it.</summary>
    public Feature? Feature { get; init; }

    /// <summary>Whether it is there at all, which is not whether it can run now (<see cref="Can"/>).</summary>
    public bool Offered => Feature is not { IsOn: false } && (There?.Invoke() ?? true);

    /// <summary>Whether what it is for is on this computer (a shell); null where it always is. Without it the command is as
    /// one whose feature is off.</summary>
    public Func<bool>? There { get; init; }

    /// <summary>Whether it can run now, which it never can while its feature is off: the menu greys it and the palette and
    /// every other list leave it out while it cannot.</summary>
    public Func<bool> Can
    {
        get => () => Offered && Needs?.Invoke() is null && can();
        init => can = value;
    }

    /// <summary>What it cannot do without (a folder): the reason while that is missing, else null. Asked before
    /// <see cref="Can"/> and <see cref="Why"/>, and while it gives a reason nothing runs it.</summary>
    public Func<string?>? Needs { get; init; }

    /// <summary>Why it cannot run, as a greyed button's tip says it ("nowhere to go back to"); none says nothing.</summary>
    public string? Why
    {
        get => Needs?.Invoke() ?? why;
        init => why = value;
    }

    /// <summary>The palette's words for it, where they say more than the menu's ("Show Explorer", "Git: Fetch").</summary>
    public string? Palette { get; init; }

    /// <summary>That it is in no menu of the window, by choice, and only the palette (and its keys) reach it: a command left
    /// out of every menu without saying so is a fault (<c>MenuRulesTests</c>).</summary>
    public bool PaletteOnly { get; init; }

    /// <summary>Whether the window hears its keys; false where the editor, a language server or the terminal hears them.</summary>
    public bool Heard { get; init; } = true;

    /// <summary>That another command the window hears has the same keys (F5 runs a script and lists a server's folder again):
    /// the press goes to the one that can run now.</summary>
    public bool SharesKeys { get; init; }

    /// <summary>Whether the window hears its keys even while a terminal has the keys, as VS Code's commands that skip the
    /// shell: the tool windows, the palettes, Find in Files, the tabs, a new window. Every other key a terminal has is the
    /// shell's (Ctrl+C, Ctrl+W, Ctrl+K, Ctrl+S and the rest mean something there).</summary>
    public bool OverShell { get; init; }

    /// <summary>Other keys the window hears for it, not shown.</summary>
    public string? AlsoKeys { get; init; }

    /// <summary>For one that turns something on and off, whether it is on: the menu ticks it.</summary>
    public Func<bool>? On { get; init; }

    public void Run()
    {
        if (Offered && Needs?.Invoke() is null)
        {
            run();
        }
    }

    private bool Hears => Heard && Offered;

    /// <summary>Whether a press is its keys, where the window hears them. A command of two keys (Ctrl+K Ctrl+Q) is never one
    /// press: <see cref="Starts"/> and <see cref="Follows"/> tell its two.</summary>
    public bool Matches(KeyEventArgs e)
    {
        if (!Hears || Keys is null || Chord is { IsTwoKeys: true })
        {
            return false;
        }
        also ??= AlsoKeys is null ? null : KeyWords.Gesture(AlsoKeys);
        return Chord!.First.Matches(e) || also?.Matches(e) == true;
    }

    /// <summary>Whether a press is the first of its two keys, where the window hears them.</summary>
    public bool Starts(KeyEventArgs e) => Hears && Chord is { IsTwoKeys: true } keys && keys.First.Matches(e);

    /// <summary>Whether a press is the second of its two keys (the first having been pressed).</summary>
    public bool Follows(KeyEventArgs e) => Hears && Chord?.Second is { } second && second.Matches(e);

    private KeyChord? Chord => Keys is null ? null : chord ??= KeyWords.Chord(Keys);
}

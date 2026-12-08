using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>Every button with words, made here (an icon's is <see cref="ToolButtons"/>'): a plain one, the accent's for the
/// one thing a form or a dialog wants done, and a compact one for what can be done with one row or one thing. A rule test
/// fails a button made anywhere else.</summary>
public static class Buttons
{
    /// <summary>A plain button showing <paramref name="words"/>.</summary>
    public static Button Of(object words, Action? run = null)
    {
        Button button = new() { Content = words };
        if (run is not null)
        {
            button.Click += (_, _) => run();
        }
        return button;
    }

    /// <summary>The one button that does what its form is for, in the accent.</summary>
    public static Button Primary(object words, Action? run = null)
    {
        Button button = Of(words, run);
        button.Classes.Add(StyleClasses.Accent);
        return button;
    }

    /// <summary>A dialog's default button, OK unless its words say what it does: Enter clicks it.</summary>
    public static Button Default(string words = "OK", Action? run = null)
    {
        Button button = Primary(words, run);
        button.IsDefault = true;
        return button;
    }

    /// <summary>A small button with words, at the caption's size (a stash's Apply), with what it does in
    /// <paramref name="tip"/>.</summary>
    public static Button Compact(string words, string tip, Action run)
    {
        Button button = Of(words, run);
        button.Classes.Add(StyleClasses.Compact);
        Tips.Text(button, tip);
        return button;
    }
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>Every icon button, made here, as Passenger's: a bar's (the title bar's, a tool window header's, the terminal
/// bar's), a control-high square with its icon at the one size every icon has (<see cref="Of"/>), or a glyph a step smaller
/// (<see cref="Glyph"/>: a chevron, a ×); and the smaller one inside a row or a tab (<see cref="Small"/>). Each has its tip,
/// the keys that do the same where there are some, its name for a screen reader, and what a click does. It never takes the
/// keys from what it acts on, so the list or editor beside it keeps them. One declared in a window's XAML is made one by
/// <see cref="Give"/>. A rule test fails an icon button made anywhere else.</summary>
public static class ToolButtons
{
    /// <summary>A bar's button showing one of the theme's icons.</summary>
    public static Button Of(string icon, string tip, Action? run = null, string? keys = null) =>
        Clicks(Made(new Button(), Icon(icon), tip, keys), run);

    /// <summary>A bar's button whose mark is a glyph, a step smaller than an icon: a chevron that opens a menu, a × or a
    /// bar that closes or hides what it stands on.</summary>
    public static Button Glyph(string icon, string tip, Action? run = null, string? keys = null) =>
        Clicks(Made(new Button(), GlyphOf(icon), tip, keys), run);

    /// <summary>A glyph's button no larger than an icon's square, inside what it acts on: a row's action, a tab's ×.</summary>
    public static Button Small(string icon, string tip, Action? run = null)
    {
        Button button = new() { Classes = { StyleClasses.Flat, StyleClasses.Small }, Content = GlyphOf(icon), Focusable = false };
        Tips.Set(button, tip);
        return Clicks(button, run);
    }

    /// <summary>A tool window's button on the stripe down the window's edge: its icon a step larger, pressed while its
    /// window shows (the active class).</summary>
    public static Button Stripe(string icon, string tip, Action run, string? keys = null)
    {
        Button button = new() { Classes = { StyleClasses.Flat, StyleClasses.Strip }, Content = Icon(icon), Focusable = false };
        Tips.Set(button, tip, keys);
        return Clicks(button, run);
    }

    /// <summary>The same button with the window's name written down the stripe in place of its icon.</summary>
    public static Button StripeNamed(string name, Action run, string? keys = null)
    {
        Button button = new()
        {
            Classes = { StyleClasses.Flat, StyleClasses.Strip, StyleClasses.Named },
            Content = new LayoutTransformControl
            {
                LayoutTransform = new RotateTransform(-90),
                Child = new TextBlock { Text = name, Classes = { StyleClasses.Caption } },
            },
            Focusable = false,
        };
        Tips.Set(button, name, keys);
        return Clicks(button, run);
    }

    /// <summary>A toggle that shows or hides a kind of thing in a list and counts them (Problems' errors, warnings and
    /// hints): an icon in its own colour (<paramref name="brush"/>), the count beside it, which <paramref name="count"/>
    /// is set through.</summary>
    public static ToggleButton Counted(string icon, string brush, string tip, out TextBlock count)
    {
        PathIcon mark = Icon(icon);
        mark[!PathIcon.ForegroundProperty] = mark.GetResourceObservable(brush).ToBinding();
        count = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
        ToggleButton button = new()
        {
            Classes = { StyleClasses.Counted },
            Focusable = false,
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Tight, Children = { mark, count } },
        };
        Tips.Set(button, tip);
        return button;
    }

    /// <summary>Makes a button a window's XAML declares (by its name alone) a bar's icon button: its icon, or with
    /// <paramref name="glyph"/> a glyph, its tip and keys.</summary>
    public static T Give<T>(T button, string icon, string tip, string? keys = null, bool glyph = false)
        where T : Button => Made(button, glyph ? GlyphOf(icon) : Icon(icon), tip, keys);

    private static T Made<T>(T button, Control mark, string tip, string? keys)
        where T : Button
    {
        button.Classes.Add(StyleClasses.Flat);
        button.Classes.Add(StyleClasses.Tool);
        button.Content = mark;
        button.Focusable = false;
        Tips.Set(button, tip, keys);
        return button;
    }

    private static T Clicks<T>(T button, Action? run)
        where T : Button
    {
        if (run is not null)
        {
            button.Click += (_, _) => run();
        }
        return button;
    }

    private static PathIcon Icon(string key) => new() { Data = Icons.Get(key) };

    private static PathIcon GlyphOf(string key) => new() { Data = Icons.Get(key), Classes = { StyleClasses.Glyph } };
}

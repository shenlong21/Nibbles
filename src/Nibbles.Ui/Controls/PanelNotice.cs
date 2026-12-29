using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>What a side window's bar says about what it lists (an operation under way, why something could not be read), with
/// the one thing that can be done about it beside the words, or under them in a narrow side (<see cref="BesideOrUnder"/>).
/// The words can be selected and copied. Hidden while there are none.</summary>
public sealed class PanelNotice : Decorator
{
    private readonly SelectableTextBlock words = new()
    {
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center,
        // The room a flat button gives its words, so that a link under them starts where they do.
        Margin = Insets.Flat,
        Classes = { StyleClasses.Caption },
    };

    private readonly BesideOrUnder line;

    public PanelNotice()
    {
        line = new BesideOrUnder(words);
        Child = line;
        IsVisible = false;
    }

    /// <summary>Says <paramref name="text"/> in a theme's brush (a <c>BrushKeys</c> key), with <paramref name="offered"/>
    /// beside it if there is one; null goes away.</summary>
    public void Show(string? text, string brush, Button? offered = null)
    {
        IsVisible = text is not null;
        words.Text = text;
        words.Bind(SelectableTextBlock.ForegroundProperty, words.GetResourceObservable(brush));
        line.Actions.Clear();
        if (offered is not null)
        {
            line.Actions.Add(offered);
        }
    }
}

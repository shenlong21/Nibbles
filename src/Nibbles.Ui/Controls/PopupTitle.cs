using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>A popup's title row, as Passenger's: its name, what it found beside the name ("12 matches in 3 files"), a ring
/// while it is searching, and at the end a link (Open in Find Window). The found words give way, with an ellipsis, before the
/// link does. Made by <see cref="PopupBox"/>, which every popup is.</summary>
public sealed class PopupTitle : Border
{
    private readonly TextBlock name = new() { Classes = { StyleClasses.PaneTitle }, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock found = new() { Classes = { StyleClasses.Strong }, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, IsVisible = false };
    private readonly WorkingRing working = new() { IsVisible = false };
    private readonly ShrinkingRow start;
    private readonly ShrinkingRow end = new() { VerticalAlignment = VerticalAlignment.Center, [DockPanel.DockProperty] = Dock.Right };
    private Button? link;

    internal PopupTitle(string text)
    {
        name.Text = text;
        start = new ShrinkingRow { Spacing = Gaps.Small, VerticalAlignment = VerticalAlignment.Center, Children = { name, found, working } };
        Padding = Insets.PopupTitle;
        Child = new ToolbarRow { Children = { start, end } };
    }

    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>The popup's name.</summary>
    public string? Text
    {
        get => name.Text;
        set => name.Text = value;
    }

    /// <summary>What the popup found, beside its name; none shows nothing.</summary>
    public string? Found
    {
        get => found.Text;
        set
        {
            found.Text = value;
            found.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    /// <summary>Whether the popup is searching: the ring turns beside what it found.</summary>
    public bool Working
    {
        get => working.IsVisible;
        set => working.IsVisible = value;
    }

    /// <summary>Puts a link at the title's end (Open in Find Window), its <paramref name="tip"/> and the <paramref name="keys"/>
    /// that do the same, and returns it so that the popup can grey it. A greyed link still shows its tip.</summary>
    public Button Link(string words, string tip, string? keys, Action act)
    {
        if (link is not null)
        {
            end.Children.Remove(link);
        }
        Button made = Buttons.Of(words, act);
        made.Classes.Add(StyleClasses.Flat);
        made.Classes.Add(StyleClasses.Link);
        made.Classes.Add(StyleClasses.Caption);
        // A flat button is not reached by Tab; the link is one of the popup's tab stops.
        made.Focusable = true;
        Tips.Set(made, tip, keys);
        ToolTip.SetShowOnDisabled(made, true);
        end.Children.Add(made);
        link = made;
        return made;
    }

    /// <summary>Whether the link can be used; it stands greyed while it cannot.</summary>
    public bool LinkEnabled
    {
        get => link?.IsEnabled ?? false;
        set
        {
            if (link is not null)
            {
                link.IsEnabled = value;
            }
        }
    }
}

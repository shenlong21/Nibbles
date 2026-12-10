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
    private (string Tip, string? Keys) linkTip;
    private string? linkWhyNot;

    internal PopupTitle(string text)
    {
        name.Text = text;
        start = new ShrinkingRow { Spacing = Gaps.Small, VerticalAlignment = VerticalAlignment.Center, Children = { name, found, working } };
        Padding = Insets.PopupTitle;
        Child = new ToolbarRow { Children = { start, end } };
    }

    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>Raised when the popup's name changes; <see cref="PopupBox"/> names itself for a screen reader from it.</summary>
    internal event Action<string?>? Renamed;

    /// <summary>The popup's name.</summary>
    public string? Text
    {
        get => name.Text;
        set
        {
            name.Text = value;
            Renamed?.Invoke(value);
        }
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
        linkTip = (tip, keys);
        ToolTip.SetShowOnDisabled(made, true);
        end.Children.Add(made);
        link = made;
        TipLink();
        return made;
    }

    /// <summary>Whether the link can be used; it stands greyed while it cannot, its tip saying why
    /// (<see cref="LinkWhyNot"/>).</summary>
    public bool LinkEnabled
    {
        get => link?.IsEnabled ?? false;
        set
        {
            if (link is not null)
            {
                link.IsEnabled = value;
                TipLink();
            }
        }
    }

    /// <summary>Why the link is greyed ("nothing found yet"), which its tip says while it is.</summary>
    public string? LinkWhyNot
    {
        get => linkWhyNot;
        set
        {
            linkWhyNot = value;
            TipLink();
        }
    }

    private void TipLink()
    {
        if (link is null)
        {
            return;
        }
        (string tip, string? keys) = linkTip;
        if (!link.IsEnabled && linkWhyNot is { } why)
        {
            Tips.Greyed(link, tip, keys, why);
        }
        else
        {
            Tips.Set(link, tip, keys);
        }
    }
}

using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>What a list or a panel says in place of what it would show: its words, muted and centred, and under them, while
/// one is offered, a link to what would give it something to show ("New connection"), or a button where that is the one thing
/// to do ("Open Folder"). The one place such words are made, so
/// every empty panel looks and reads alike.</summary>
public sealed class EmptyState : StackPanel
{
    private readonly TextBlock words = new()
    {
        TextWrapping = TextWrapping.Wrap,
        TextAlignment = TextAlignment.Center,
        Classes = { StyleClasses.Muted, StyleClasses.Caption },
        MaxWidth = PopupFrame.Narrow,
    };

    private readonly Button link = new() { Classes = { StyleClasses.Flat, StyleClasses.Link }, HorizontalAlignment = HorizontalAlignment.Center, IsVisible = false };
    private readonly Button button;
    private readonly WorkingRing ring = new() { HorizontalAlignment = HorizontalAlignment.Center, IsVisible = false };
    private Action? offered;

    public EmptyState()
    {
        Spacing = Gaps.Tight;
        Margin = Insets.Group;
        VerticalAlignment = VerticalAlignment.Center;
        Children.Add(ring);
        Children.Add(words);
        Children.Add(link);
        link.Click += (_, _) => offered?.Invoke();
        button = Buttons.Of(string.Empty, () => offered?.Invoke());
        button.HorizontalAlignment = HorizontalAlignment.Center;
        button.IsVisible = false;
        Children.Add(button);
    }

    /// <summary>Says <paramref name="text"/>, and offers <paramref name="action"/> under it, if there is one.</summary>
    public void Say(string text, string? linkText = null, Action? action = null)
    {
        ring.IsVisible = false;
        words.Text = text;
        offered = action;
        link.Content = linkText;
        link.IsVisible = linkText is not null && action is not null;
        button.IsVisible = false;
    }

    /// <summary>Says <paramref name="text"/>, with a button under it that says <paramref name="buttonText"/> and runs
    /// <paramref name="action"/>.</summary>
    public void Offer(string text, string buttonText, Action action)
    {
        Say(text);
        offered = action;
        button.Content = buttonText;
        button.IsVisible = true;
    }

    /// <summary>Says <paramref name="text"/> ("Connecting…") with a <see cref="WorkingRing"/> turning over it, while
    /// something is being worked on; <see cref="Say"/> takes the ring away.</summary>
    public void Working(string text)
    {
        Say(text);
        ring.IsVisible = true;
    }
}

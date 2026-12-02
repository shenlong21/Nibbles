using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App;

/// <summary>What a list or a panel says in place of what it would show: its words, muted and centred, and under them, while
/// one is offered, a link to what would give it something to show ("New connection"). The one place such words are made, so
/// every empty panel looks and reads alike.</summary>
internal sealed class EmptyState : StackPanel
{
    private readonly TextBlock words = new()
    {
        TextWrapping = TextWrapping.Wrap,
        TextAlignment = TextAlignment.Center,
        FontSize = TextSizes.Caption,
        MaxWidth = PopupFrame.Narrow,
    };

    private readonly Button link = new() { Classes = { "flat", "link" }, HorizontalAlignment = HorizontalAlignment.Center, IsVisible = false };
    private Action? offered;

    public EmptyState()
    {
        Spacing = Gaps.Tight;
        Margin = Insets.Group;
        VerticalAlignment = VerticalAlignment.Center;
        Children.Add(words);
        Children.Add(link);
        words.Bind(TextBlock.ForegroundProperty, words.GetResourceObservable("MutedBrush"));
        link.Bind(TemplatedControl.ForegroundProperty, link.GetResourceObservable("Syntax.Link"));
        link.Click += (_, _) => offered?.Invoke();
    }

    /// <summary>Says <paramref name="text"/>, and offers <paramref name="action"/> under it, if there is one.</summary>
    public void Say(string text, string? linkText = null, Action? action = null)
    {
        words.Text = text;
        offered = action;
        link.Content = linkText;
        link.IsVisible = linkText is not null && action is not null;
    }
}

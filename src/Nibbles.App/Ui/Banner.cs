using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.App;

/// <summary>How a banner's words are coloured: a notice, or a warning.</summary>
internal enum BannerKind
{
    Notice,
    Warning,
}

/// <summary>A line of words over what it speaks of (an editor's file), docked at its top on the banner's tint, its actions at
/// its right. Hidden until it has something to say; the one place such a line is made, so the notice that a file changed on
/// disk and the next one look alike.</summary>
internal sealed class Banner : Border
{
    private readonly TextBlock words = new() { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel actions = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Small };

    public Banner()
    {
        Padding = Insets.Flat;
        IsVisible = false;
        DockPanel.SetDock(this, Dock.Top);
        DockPanel.SetDock(actions, Dock.Right);
        Child = new DockPanel { Children = { actions, words } };
    }

    /// <summary>Says <paramref name="text"/> with the actions given (each a label and what it does), or goes away when the
    /// text is null.</summary>
    public void Show(string? text, BannerKind kind = BannerKind.Warning, params (string Label, Action Do)[] choices)
    {
        IsVisible = text is not null;
        this.Bind(BackgroundProperty, this.GetResourceObservable(kind == BannerKind.Warning ? "WarningBrush" : "NoticeBrush"));
        words.Text = text;
        words.Classes.Set("warning", kind == BannerKind.Warning);
        actions.Children.Clear();
        foreach ((string label, Action act) in choices)
        {
            // Not focusable: taking the editor's focus would save the edits before they are dropped.
            Button button = new() { Content = label, Focusable = false };
            button.Click += (_, _) => act();
            actions.Children.Add(button);
        }
    }
}

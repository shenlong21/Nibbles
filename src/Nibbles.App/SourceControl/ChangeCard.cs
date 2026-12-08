using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>What a press on a change bar shows, as Passenger's: what can be done with the change, over the lines as they
/// were staged.</summary>
internal static class ChangeCard
{
    /// <summary>Opens it by the pointer, over <paramref name="editor"/>.</summary>
    public static void Show(Control editor, ChangeHunk hunk, Action discard, Action diff)
    {
        Flyout card = new() { Placement = PlacementMode.Pointer };
        StackPanel content = new() { Spacing = Gaps.Small, MaxWidth = PopupFrame.Wide };
        content.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = Gaps.Small,
            Children =
            {
                Buttons.Of("Discard change", () =>
                {
                    card.Hide();
                    discard();
                }),
                Buttons.Of("Show diff", () =>
                {
                    card.Hide();
                    diff();
                }),
            },
        });
        content.Children.Add(hunk.Before.Count == 0
            ? new TextBlock { Text = "These lines are new.", Classes = { StyleClasses.Muted, StyleClasses.Caption } }
            : new ScrollViewer
            {
                MaxHeight = Sizes.TextAreaMost,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new SelectableTextBlock { Text = string.Join('\n', hunk.Before), Classes = { StyleClasses.Code } },
            });
        card.Content = content;
        card.ShowAt(editor, true);
    }
}

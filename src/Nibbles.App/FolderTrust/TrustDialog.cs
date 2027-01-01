using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Nibbles.Core.Trust;

namespace Nibbles.App.FolderTrust;

/// <summary>The question whether a folder is trusted. It closes with a <see cref="TrustAnswer"/>, or with nothing where it was
/// put off (Escape, the close button, the window going). No key answers it of itself: the keys start on the words, and Enter
/// does nothing even on a button, which Space presses.</summary>
internal sealed class TrustDialog : DialogWindow
{
    public TrustDialog(TrustPlace place) : base(FolderTrustWords.Title, PopupFrame.Medium)
    {
        SelectableTextBlock name = Words(FolderTrustWords.Name(place), StyleClasses.Strong);
        StackPanel head = new() { Spacing = Gaps.Hair, Children = { name, Words(place.Folder, StyleClasses.Muted) } };
        if (FolderTrustWords.OpenedAs(place) is { } openedAs)
        {
            head.Children.Add(Words(openedAs, StyleClasses.Muted));
        }
        StackPanel body = new() { Spacing = Gaps.Wide, Children = { head } };
        foreach (string words in new[] { FolderTrustWords.Covers(place), FolderTrustWords.History(place), FolderTrustWords.Runs,
            FolderTrustWords.Without, FolderTrustWords.Parent(place) }.OfType<string>())
        {
            body.Children.Add(Words(words));
        }
        List<Button> answers = [Answer(FolderTrustWords.Trust, TrustAnswer.Trust)];
        if (place.Parent is not null)
        {
            answers.Add(Answer(FolderTrustWords.TrustParent, TrustAnswer.TrustParent));
        }
        answers.Add(Answer(FolderTrustWords.Refuse, TrustAnswer.Refuse));
        // Very long paths are scrolled, the buttons staying where they are.
        Content = Dialogs.WithFooter(new ScrollViewer { MaxHeight = Sizes.ListMost, Content = body }, [.. answers]);
        // Before a button hears it: a focused one would take Enter for a click.
        AddHandler(KeyDownEvent, HoldEnter, RoutingStrategies.Tunnel);
        Opened += (_, _) => name.Focus();
    }

    private Button Answer(string words, TrustAnswer answer) => Buttons.Of(words, () => Close(answer));

    private static void HoldEnter(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
        }
    }

    private static SelectableTextBlock Words(string words, string? style = null)
    {
        SelectableTextBlock block = new() { Text = words, TextWrapping = TextWrapping.Wrap };
        if (style is not null)
        {
            block.Classes.Add(style);
        }
        return block;
    }
}

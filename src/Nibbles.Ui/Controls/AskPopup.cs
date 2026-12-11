using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>A popup that asks for one short answer (a line to go to): a <see cref="PopupBox"/> of the narrow width holding
/// one entry and a hint line under it. It tells what was typed as it is typed (<see cref="Typed"/>, so the window can move
/// ahead of the answer, as Go to Line does), what was chosen on Enter (<see cref="Chosen"/>) and, through
/// <see cref="PopupBox.GaveUp"/>, Escape. The layer it shows on closes it.</summary>
public sealed class AskPopup : PopupBox
{
    private readonly TextBox entry;
    private readonly TextBlock hint = new() { Classes = { StyleClasses.Caption, StyleClasses.Muted }, TextWrapping = TextWrapping.Wrap };

    /// <param name="title">The popup's name ("Go to Line").</param>
    /// <param name="placeholder">What the empty entry says it takes.</param>
    /// <param name="hint">The line under the entry, which <see cref="Hint"/> changes.</param>
    public AskPopup(string title, string placeholder, string hint = "") : base(title, PopupFrame.Narrow)
    {
        entry = SearchBox.InPopup(title, placeholder);
        Hint = hint;
        Body = new StackPanel { Spacing = Gaps.Tight, Margin = Insets.Small, Children = { entry, this.hint } };
        entry.TextChanged += (_, _) => Typed?.Invoke(Text);
    }

    /// <summary>Raised with the entry's whole text on each change, and on <see cref="Text"/> being set.</summary>
    public event Action<string>? Typed;

    /// <summary>Raised with the text when Enter is pressed.</summary>
    public event Action<string>? Chosen;

    /// <summary>What the entry holds.</summary>
    public string Text
    {
        get => entry.Text ?? string.Empty;
        set => entry.Text = value;
    }

    /// <summary>The line under the entry; it is hidden while empty.</summary>
    public string Hint
    {
        get => hint.Text ?? string.Empty;
        set
        {
            hint.Text = value;
            hint.IsVisible = value.Length > 0;
        }
    }

    /// <summary>Puts the keys in the entry, its text selected, so that typing replaces it.</summary>
    public void FocusField()
    {
        entry.Focus();
        entry.SelectAll();
    }

    protected override void Choose() => Chosen?.Invoke(Text);
}

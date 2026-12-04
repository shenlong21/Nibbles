using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>Every search field, made here alike: its words at the body's size (<c>TextBox.search</c>), a name a screen
/// reader says, and, in a panel or a page, a magnifier before its words (<see cref="Of"/>). A popup that is itself a search
/// (Find in Files) takes its field from <see cref="InPopup"/>, with no magnifier: its title says what it is.</summary>
public static class SearchBox
{
    /// <summary>A search field named <paramref name="name"/> ("Filter files"), which its placeholder says too unless it is
    /// given words of its own.</summary>
    public static TextBox Of(string name, string? placeholder = null)
    {
        PathIcon magnifier = new()
        {
            Width = Sizes.IconSmall,
            Height = Sizes.IconSmall,
            Margin = new Thickness(Insets.Field.Left, 0, 0, 0),
            Data = Icons.Get(IconKeys.Search),
        };
        TextBox box = InPopup(name, placeholder ?? name);
        box.InnerLeftContent = magnifier;
        return box;
    }

    /// <summary>The field of a popup that is a search, named <paramref name="name"/> (its title), its placeholder saying
    /// what it finds.</summary>
    public static TextBox InPopup(string name, string placeholder)
    {
        TextBox box = new() { Classes = { StyleClasses.Search }, PlaceholderText = placeholder };
        AutomationProperties.SetName(box, name);
        return box;
    }
}

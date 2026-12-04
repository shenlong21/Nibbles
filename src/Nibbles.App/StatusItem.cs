using Avalonia.Controls;

namespace Nibbles.App;

/// <summary>One fact in the status bar. Where it can be changed it is a button, with a hover, and says so in its tip.</summary>
internal sealed class StatusItem : Button
{
    public StatusItem()
    {
        Classes.Add(StyleClasses.Flat);
        Classes.Add(StyleClasses.Status);
        Focusable = false;
    }

    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>Whether a click does anything; if not, it only reads.</summary>
    public bool Changes
    {
        get => IsHitTestVisible;
        set
        {
            IsHitTestVisible = value;
            Classes.Set(StyleClasses.Passive, !value);
        }
    }

    public string? Text
    {
        get => Content as string;
        set
        {
            Content = value;
            IsVisible = !string.IsNullOrEmpty(value);
        }
    }
}

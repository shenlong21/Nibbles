using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>One fact in the status bar, made by <see cref="StatusBar.Add"/>. Where it can be changed it is a button, with a
/// hover, and says so in its tip. It shows while it has words.</summary>
public sealed class StatusItem : Button
{
    private readonly TextBlock? words;

    internal StatusItem(string? icon)
    {
        Classes.Add(StyleClasses.Flat);
        Classes.Add(StyleClasses.Status);
        Focusable = false;
        IsVisible = false;
        if (icon is not null)
        {
            words = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = Gaps.Tight,
                Children =
                {
                    new PathIcon { Data = Icons.Get(icon), Width = Sizes.IconStatus, Height = Sizes.IconStatus },
                    words,
                },
            };
        }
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
        get => words is null ? Content as string : words.Text;
        set
        {
            if (words is null)
            {
                Content = value;
            }
            else
            {
                words.Text = value;
            }
            IsVisible = !string.IsNullOrEmpty(value);
        }
    }
}

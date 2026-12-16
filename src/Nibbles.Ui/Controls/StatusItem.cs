using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>An icon in a theme's brush with an optional count beside it, as a <see cref="StatusItem"/> shows a fact that a
/// mark and a number say better than words (the changes, the problems). <paramref name="Icon"/> is an
/// <see cref="IconKeys"/> key and <paramref name="Brush"/> a <c>BrushKeys</c> key.</summary>
public sealed record StatusMark(string Icon, string Brush, string? Count = null);

/// <summary>One fact in the status bar, made by <see cref="StatusBar.Add"/>. Where it can be changed it is a button, with a
/// hover, and says so in its tip. It shows while it has words or marks.</summary>
public sealed class StatusItem : Button
{
    private readonly string? keys;
    private TextBlock? words;
    private StackPanel? marks;
    private WorkingRing? ring;
    private int marked;

    internal StatusItem(string? icon, string? keys = null)
    {
        this.keys = keys;
        Classes.Add(StyleClasses.Flat);
        Classes.Add(StyleClasses.Status);
        Focusable = false;
        IsVisible = false;
        if (icon is not null)
        {
            StackPanel row = Row();
            row.Children.Insert(0, new PathIcon { Data = Icons.Get(icon), Width = Sizes.IconStatus, Height = Sizes.IconStatus });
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

    /// <summary>Sets the tip again (its name, as <see cref="StatusBar.Add"/> was given it), with the keys it was given.</summary>
    public string Tip
    {
        set => Tips.Set(this, value, keys);
    }

    /// <summary>Whether something is being worked on: a <see cref="WorkingRing"/> turns before the words while true, and the
    /// item shows even with no words.</summary>
    public bool Working
    {
        get => ring?.IsVisible == true;
        set
        {
            if (Working == value)
            {
                return;
            }
            Row();
            if (ring is null)
            {
                ring = new WorkingRing { IsVisible = false };
                StackPanel row = (StackPanel)Content!;
                row.Children.Insert(row.Children.IndexOf(words!), ring);
            }
            ring.IsVisible = value;
            Refresh();
        }
    }

    public string? Text
    {
        get => words is null ? Content as string : words.Text;
        set
        {
            if (words is null)
            {
                if (marked == 0)
                {
                    Content = value;
                    IsVisible = !string.IsNullOrEmpty(value);
                    return;
                }
                Row();
            }
            words!.Text = value;
            words.IsVisible = !string.IsNullOrEmpty(value);
            Refresh();
        }
    }

    /// <summary>Shows the item while it has words, marks or a ring.</summary>
    private void Refresh() => IsVisible = words!.IsVisible || marked > 0 || ring?.IsVisible == true;

    /// <summary>Shows <paramref name="marks"/>, each an icon in its brush with its count, before the words, in place of those
    /// shown before; none takes them away.</summary>
    public void Show(IReadOnlyList<StatusMark> marks)
    {
        Row();
        this.marks!.Children.Clear();
        foreach (StatusMark mark in marks)
        {
            PathIcon icon = new() { Data = Icons.Get(mark.Icon), Width = Sizes.IconStatus, Height = Sizes.IconStatus };
            icon[!ForegroundProperty] = icon.GetResourceObservable(mark.Brush).ToBinding();
            StackPanel one = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Tight, Children = { icon } };
            if (mark.Count is { } count)
            {
                one.Children.Add(new TextBlock { Text = count, VerticalAlignment = VerticalAlignment.Center });
            }
            this.marks.Children.Add(one);
        }
        marked = marks.Count;
        this.marks.IsVisible = marked > 0;
        Refresh();
    }

    /// <summary>The panel the words stand in, with the marks' panel first, made once an icon or marks need it.</summary>
    private StackPanel Row()
    {
        if (Content is StackPanel made)
        {
            return made;
        }
        string? plain = Content as string;
        words = new TextBlock { Text = plain, VerticalAlignment = VerticalAlignment.Center, IsVisible = !string.IsNullOrEmpty(plain) };
        marks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Small, IsVisible = false };
        StackPanel row = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Tight, Children = { marks, words } };
        Content = row;
        return row;
    }
}

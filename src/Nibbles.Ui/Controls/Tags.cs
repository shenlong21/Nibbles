using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>Every badge beside what a row or a bar says, made one way: a count on the accent's round ground
/// (<c>Border.countBadge</c>), a folder's initials on the badge's ground (<c>Border.initials</c>), each with its letters in
/// <c>TextBlock.badgeText</c>, and keys in a chip (<see cref="Key"/>).</summary>
public static class Tags
{
    /// <summary>A count in a round badge (a section's changes).</summary>
    public static Border Count(int count) => new()
    {
        Classes = { StyleClasses.CountBadge },
        VerticalAlignment = VerticalAlignment.Center,
        Child = Letters(count.ToString(System.Globalization.CultureInfo.CurrentCulture)),
    };

    /// <summary>A folder's initials on a badge (a recent folder's on the Welcome screen).</summary>
    public static Border Initials(string initials) => new()
    {
        Classes = { StyleClasses.Initials },
        VerticalAlignment = VerticalAlignment.Center,
        Child = Letters(initials),
    };

    /// <summary>A kind's letter on its kind's colour (<c>Border.kindBadge</c>), as a completion's row shows it; the letter and
    /// brush from KindBadges.</summary>
    public static Border Kind(string letter, string brush)
    {
        Border badge = new()
        {
            Classes = { StyleClasses.KindBadge },
            VerticalAlignment = VerticalAlignment.Center,
            Child = Letters(letter),
        };
        badge[!Border.BackgroundProperty] = badge.GetResourceObservable(brush).ToBinding();
        return badge;
    }

    /// <summary>Keys in a small box, as the welcome screen and the tips show them.</summary>
    public static Border Key(string keys) => new()
    {
        Classes = { StyleClasses.KeyChip },
        VerticalAlignment = VerticalAlignment.Center,
        Child = new TextBlock { Text = keys, Classes = { StyleClasses.Small }, Opacity = Fades.Soft },
    };

    /// <summary>A word in a chip, for a tab's or a bar's state ("Saved with sudo", "Read only"); <paramref name="tip"/> is
    /// its tip, when it has one.</summary>
    public static Border Word(string text, string? tip = null)
    {
        Border chip = new()
        {
            Classes = { StyleClasses.WordChip },
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = text, Classes = { StyleClasses.Small } },
        };
        Tips.Text(chip, tip);
        return chip;
    }

    private static TextBlock Letters(string text) => new()
    {
        Text = text,
        Classes = { StyleClasses.BadgeText },
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };
}

using Avalonia.Media;
using Nibbles.Core.Theming;

namespace Nibbles.App;

/// <summary>The colour a Git status letter or change mark is shown in, by the theme.</summary>
internal static class GitLook
{
    public static readonly SolidColorBrush Added = new(), Modified = new(), Deleted = new(), Conflict = new();

    /// <summary>Takes the colours of the theme in place; the brushes are kept, so what holds one follows the theme.</summary>
    public static void Use(ThemeColours theme)
    {
        Added.Color = Themes.Avalonia(theme.Solid("GitAddedBrush"));
        Modified.Color = Themes.Avalonia(theme.Solid("GitModifiedBrush"));
        Deleted.Color = Themes.Avalonia(theme.Solid("GitDeletedBrush"));
        Conflict.Color = Themes.Avalonia(theme.Solid("GitConflictBrush"));
    }

    public static IBrush Of(char letter) => letter switch
    {
        'A' or 'U' => Added,
        'D' => Deleted,
        '!' => Conflict,
        _ => Modified,
    };
}

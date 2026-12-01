using Avalonia.Media;

namespace Nibbles.App;

/// <summary>The colour a Git status letter or change mark is shown in, as Passenger's.</summary>
internal static class GitLook
{
    public static readonly IBrush Added = Brush.Parse("#2BA676");
    public static readonly IBrush Modified = Brush.Parse("#3A6FE0");
    public static readonly IBrush Deleted = Brush.Parse("#8C97AC");
    public static readonly IBrush Conflict = Brush.Parse("#E0566A");

    public static IBrush Of(char letter) => letter switch
    {
        'A' or 'U' => Added,
        'D' => Deleted,
        '!' => Conflict,
        _ => Modified,
    };
}

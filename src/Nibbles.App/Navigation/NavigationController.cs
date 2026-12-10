using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Navigation;

/// <summary>Back and Forward through where the person has been: told of each jump and each file shown.</summary>
internal sealed class NavigationController(INavigationHost host)
{
    private readonly PlaceHistory history = new();
    private EditorTab? shown;
    private bool moving;

    /// <summary>Raised when where Back or Forward can go may have changed, for the buttons that show it.</summary>
    public event Action? Changed;

    public bool CanGoBack => history.CanGoBack;

    public bool CanGoForward => history.CanGoForward;

    private Place? Here => host.ActiveEditor is { } tab ? Of(tab) : null;

    /// <summary>The tab in front was shown: a file left for it is remembered.</summary>
    public void Shown(EditorTab? tab)
    {
        if (tab is null || tab == shown)
        {
            return;
        }
        if (shown is not null && !moving)
        {
            history.Switched(Of(shown));
        }
        shown = tab;
        Changed?.Invoke();
    }

    /// <summary>Does a jump (to a match, a definition, a line), remembering where it was made from.</summary>
    public void Jump(Action go)
    {
        Place? from = Here;
        Move(go);
        if (from is not null)
        {
            history.Left(from);
        }
        Changed?.Invoke();
    }

    public void Back() => Go(history.Back(Here, File.Exists));

    public void Forward() => Go(history.Forward(Here, File.Exists));

    private void Go(Place? place)
    {
        if (place is not null)
        {
            Move(() => host.GoTo(place));
        }
        Changed?.Invoke();
    }

    private void Move(Action go)
    {
        bool was = moving;
        moving = true;
        try
        {
            go();
        }
        finally
        {
            moving = was;
        }
    }

    private static Place Of(EditorTab tab) => new(tab.Path, tab.Editor.CaretPosition.Line + 1, tab.Editor.CaretPosition.Column + 1);
}

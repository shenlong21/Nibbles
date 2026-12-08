using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Nibbles.App.Navigation;
using Nibbles.Core.Text;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as Back and Forward see it (<see cref="INavigationHost"/>).</summary>
internal sealed partial class MainWindow : INavigationHost
{
    private readonly NavigationController navigation;

    EditorTab? INavigationHost.ActiveEditor => Active;

    void INavigationHost.GoTo(Place place)
    {
        OpenFile(place.File);
        Dispatcher.UIThread.Post(() => Active?.Go(place.Line, place.Column, 0));
    }

    /// <summary>The mouse's side buttons go back and forward, as in a browser.</summary>
    private void StartNavigation() => AddHandler(PointerPressedEvent, (_, e) =>
    {
        PointerPointProperties pressed = e.GetCurrentPoint(this).Properties;
        if (pressed.IsXButton1Pressed)
        {
            e.Handled = true;
            navigation.Back();
        }
        else if (pressed.IsXButton2Pressed)
        {
            e.Handled = true;
            navigation.Forward();
        }
    }, RoutingStrategies.Tunnel);

    /// <summary>Opens a file with a stretch of it chosen, as a jump Back returns from.</summary>
    private void JumpTo(string path, int line, int column, int length) => navigation.Jump(() =>
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    });
}

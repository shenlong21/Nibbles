using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Nibbles.App.Navigation;
using Nibbles.App.ServerFiles;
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

    void INavigationHost.ShowPopup(PopupBox popup) => Popups.Show(popup);

    void INavigationHost.ClosePopup() => Popups.Close();

    void INavigationHost.Say(string text) => StatusBar.Said = text;

    /// <summary>Opens the Go to Line popup (Ctrl+G, and the caret item of the status bar).</summary>
    internal void ShowGoToLine() => navigation.GoToLine();

    /// <summary>Goes back to where the text was last changed; again, to the change before it.</summary>
    internal void GoToLastEdit() => navigation.LastEdit();

    /// <summary>Goes to the next use of the symbol at the caret.</summary>
    internal void GoToNextUsage() => Passenger.Core.UnawaitedWork.Observe(languageServers.StepUsage(next: true));

    /// <summary>Goes to the previous use of the symbol at the caret.</summary>
    internal void GoToPreviousUsage() => Passenger.Core.UnawaitedWork.Observe(languageServers.StepUsage(next: false));

    /// <summary>Puts the caret at the start of the declaration below it.</summary>
    internal void GoToMethodDown() => Passenger.Core.UnawaitedWork.Observe(languageServers.MoveByDeclaration(down: true));

    /// <summary>Puts the caret at the start of the declaration above it.</summary>
    internal void GoToMethodUp() => Passenger.Core.UnawaitedWork.Observe(languageServers.MoveByDeclaration(down: false));

    /// <summary>The mouse's side buttons go back and forward, as in a browser.</summary>
    private void StartNavigation() => AddHandler(PointerPressedEvent, (_, e) =>
    {
        PointerPointProperties pressed = e.GetCurrentPoint(this).Properties;
        if (pressed.IsXButton1Pressed)
        {
            e.Handled = true;
            GoBack();
        }
        else if (pressed.IsXButton2Pressed)
        {
            e.Handled = true;
            GoForward();
        }
    }, RoutingStrategies.Tunnel);

    /// <summary>Back: the folders a server's page has seen while it is in front, else the places.</summary>
    private void GoBack()
    {
        if (tabBar.Selected is ServerPage)
        {
            server.Back();
        }
        else
        {
            navigation.Back();
        }
    }

    /// <summary>Forward: the same, the other way.</summary>
    private void GoForward()
    {
        if (tabBar.Selected is ServerPage)
        {
            server.Forward();
        }
        else
        {
            navigation.Forward();
        }
    }

    /// <summary>Opens a file with a stretch of it chosen, as a jump Back returns from.</summary>
    private void JumpTo(string path, int line, int column, int length) => navigation.Jump(() =>
    {
        OpenFile(path);
        Dispatcher.UIThread.Post(() => Active?.Go(line, column, length));
    });
}

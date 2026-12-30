using Avalonia;
using Avalonia.Controls;
using Nibbles.App.Windows;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>What the owner of the windows asks of one of them.</summary>
internal interface IAppWindow
{
    /// <summary>The folder that is this window's own; null on a window with none.</summary>
    string? OwnFolder { get; }

    /// <summary>Whether it is a window with no folder of its own that has nothing open: no tab and no dialog.</summary>
    bool IsBlank { get; }

    /// <summary>The password it put on the clipboard and has not cleared, or null.</summary>
    string? SecretCopied { get; }

    /// <summary>Whether a file is open in one of its tabs.</summary>
    bool Holds(string file);

    /// <summary>Takes a folder as its own, its tabs with it.</summary>
    Task TakeFolderAsync(string folder);

    void OpenFile(string path);

    /// <summary>Comes to the front: a minimized window is put back as it was, and an open dialog comes forward.</summary>
    void ComeToFront();

    /// <summary>It is the window last in front now.</summary>
    void CameForward();

    /// <summary>Says something in the status bar.</summary>
    void Say(string words);

    /// <summary>Tells something that stays until it is dismissed, in the notice over the editor.</summary>
    void ShowNotice(string words);

    /// <summary>Shows what the updates have to say in the status bar; nothing where there are no words.</summary>
    void ShowUpdate(string? words, string? tip);

    void OpenWeb(Uri page);

    /// <summary>Closes the window as the person would, asking what closing asks. True once it has closed, false where it
    /// stayed open.</summary>
    Task<bool> CloseAsync();
}

/// <summary>The window as its owner sees it (<see cref="WindowsController"/>).</summary>
internal sealed partial class MainWindow : IAppWindow
{
    private readonly WindowsController owner;
    private StatusItem updateStatus = null!;
    private string? windowNotice;

    /// <summary>What a minimized window is put back to.</summary>
    private WindowState stateBefore = WindowState.Normal;

    /// <summary>Where what must start somewhere starts: the open folder, else home (a terminal, Save As, Clone, a relative
    /// path typed in Vim). Nothing is listed, searched or watched there, and programs are not looked for there.</summary>
    private string Standing => Folder ?? owner.Home;

    string? IAppWindow.OwnFolder => Folder;

    bool IAppWindow.IsBlank => Folder is null && tabBar.Count == 0 && OwnedWindows.Count == 0;

    string? IAppWindow.SecretCopied => connections.SecretOnClipboard;

    bool IAppWindow.Holds(string file) => tabBar.All.OfType<EditorTab>().Any(tab => Paths.Same(tab.Path, file));

    Task IAppWindow.TakeFolderAsync(string folder) => OpenFolderAtAsync(folder);

    void IAppWindow.ComeToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = stateBefore;
        }
        Activate();
        // A dialog is asking something: it comes forward, and what is opened goes beneath it.
        Avalonia.Controls.Window top = this;
        while (top.OwnedWindows.Count > 0)
        {
            top = top.OwnedWindows[^1];
        }
        if (top != this)
        {
            top.Activate();
        }
    }

    void IAppWindow.CameForward()
    {
        // Folders may have been opened in other windows since the page was filled.
        if (Empty.IsVisible)
        {
            ShowWelcome();
        }
    }

    void IAppWindow.Say(string words) => StatusBar.Said = words;

    public void ShowNotice(string words)
    {
        windowNotice = words;
        ShowProblem();
    }

    public void ShowUpdate(string? words, string? tip)
    {
        updateStatus.Text = words;
        if (tip is not null)
        {
            Tips.Set(updateStatus, tip);
        }
    }

    void IAppWindow.OpenWeb(Uri page) => OpenWeb(page);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && WindowState != WindowState.Minimized)
        {
            stateBefore = WindowState;
        }
    }

    /// <summary>Puts a new window a little off the one it was opened from, on that one's screen.</summary>
    public void SitBeside(MainWindow other)
    {
        if ((other.Screens.ScreenFromWindow(other) ?? other.Screens.Primary) is not { } screen)
        {
            return;
        }
        PixelRect area = screen.WorkingArea;
        int step = (int)(Sizes.WindowStep * screen.Scaling);
        // A maximized window stands nowhere of its own: from the screen's corner.
        PixelPoint from = other.WindowState == WindowState.Normal ? other.Position : area.TopLeft;
        PixelPoint at = new(from.X + step, from.Y + step);
        if (!area.Contains(new PixelPoint(at.X + (int)(Width * screen.Scaling) - 1, at.Y + (int)(Height * screen.Scaling) - 1)) || !area.Contains(at))
        {
            at = new PixelPoint(area.X + step, area.Y + step);
        }
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = at;
    }

    private void StartUpdateStatus()
    {
        // Stays for as long as the window: the status bar's words go with the next tab.
        if (owner.KeptNothing is { } why)
        {
            StatusBar.Add(WindowsWords.NotKeptTip(why), apart: true).Text = WindowsWords.NotKept;
        }
        updateStatus = StatusBar.Add("Updates", click: () => owner.Updates.Clicked(), apart: true);
    }

    private void DismissNotice()
    {
        windowNotice = null;
        ShowProblem();
    }
}

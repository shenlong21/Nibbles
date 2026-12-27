using Nibbles.App.Windows;

namespace Nibbles.App.Shell;

/// <summary>What the owner of the windows asks of one of them.</summary>
internal interface IAppWindow
{
    /// <summary>The folder that is this window's own; null on a window with none.</summary>
    string? OwnFolder { get; }

    /// <summary>Says something in the status bar.</summary>
    void Say(string words);

    /// <summary>Tells something that stays until it is dismissed, in the notice over the editor.</summary>
    void ShowNotice(string words);

    /// <summary>Shows what the updates have to say in the status bar; nothing where there are no words.</summary>
    void ShowUpdate(string? words, string? tip);

    void OpenWeb(Uri page);

    /// <summary>Closes the window, as the person would.</summary>
    void Close();
}

/// <summary>The window as its owner sees it (<see cref="WindowsController"/>).</summary>
internal sealed partial class MainWindow : IAppWindow
{
    private readonly WindowsController owner;
    private StatusItem updateStatus = null!;
    private string? windowNotice;

    string? IAppWindow.OwnFolder => Folder;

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

    private void StartUpdateStatus() =>
        updateStatus = StatusBar.Add("Updates", click: () => owner.Updates.Clicked(), apart: true);

    private void DismissNotice()
    {
        windowNotice = null;
        ShowProblem();
    }
}

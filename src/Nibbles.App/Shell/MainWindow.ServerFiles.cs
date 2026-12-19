using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Nibbles.App.Explorer;
using Nibbles.App.ServerFiles;
using Nibbles.Core.Remote;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the servers' files see it (<see cref="IServerFilesHost"/>), and what the window skips for a tab that
/// is on a server: nothing of a remote file is local work (its history, its places, its session, its language server).</summary>
internal sealed partial class MainWindow : IServerFilesHost
{
    private readonly ServerFilesController server;
    private Border? sudoChip;

    /// <summary>The servers' files, which the tests give a fake server and look through.</summary>
    internal ServerFilesController ServerWork => server;

    /// <summary>The tabs open and the one in front, which the tests look at.</summary>
    internal IReadOnlyList<ITab> OpenTabs => tabBar.All;

    internal ITab? FrontTab => tabBar.Selected;

    internal void ShowTab(ITab tab) => tabBar.Show(tab);

    /// <summary>Closes a tab as its cross does.</summary>
    internal void CloseTab(ITab tab) => tabBar.Close(tab);

    ServerFilesController ITabsHost.Server => server;

    Window IServerFilesHost.Owner => this;

    double IServerFilesHost.FontSize => settings.EditorSize;

    ITab? IServerFilesHost.Front => tabBar.Selected;

    void IServerFilesHost.Show(ITab tab) => tabBar.Show(tab);

    void IServerFilesHost.CopyText(string text) => CopyText(text);

    Task<string?> IServerFilesHost.AskNameAsync(string title, string current) => ((IExplorerHost)this).AskNameAsync(title, current);

    async Task<bool> IServerFilesHost.ConfirmDeleteAsync(string question, IReadOnlyList<string> affected) =>
        DeleteAnswer is { } answer ? await answer(question) : await Dialogs.ConfirmAsync(this, ServerFilesWords.DeleteTitle, question, ServerFilesWords.DeleteItem, affected);

    async Task<IReadOnlyList<string>> IServerFilesHost.PickFilesAsync(string title)
    {
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, AllowMultiple = true });
        return [.. picked.Select(file => file.TryGetLocalPath()).OfType<string>()];
    }

    async Task<string?> IServerFilesHost.PickFolderAsync(string title)
    {
        IReadOnlyList<IStorageFolder> picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return picked.Select(folder => folder.TryGetLocalPath()).OfType<string>().FirstOrDefault();
    }

    Task IServerFilesHost.TellAsync(string title, string message) => Dialogs.TellAsync(this, title, message);

    void IServerFilesHost.ShowJob(JobStatus? job)
    {
        jobStatus.Working = job is not null;
        jobStatus.Text = job?.Text;
        if (job is not null)
        {
            jobStatus.Tip = job.Tip;
        }
    }

    void IServerFilesHost.Close(EditorTab tab) => tabBar.Close(tab);

    void IServerFilesHost.Connect(Connection connection) => connections.Connect(connection);

    void IServerFilesHost.Say(string text) => StatusBar.Said = text;

    void IServerFilesHost.ShowStatus()
    {
        ShowServerStatus();
        ShowSudoState();
        GreyArrows();
    }

    /// <summary>The path bar's chip, "Saved with sudo", while the tab in front saves with sudo.</summary>
    private void ShowSudoState() =>
        PathState.Content = server.SavesWithSudo(tabBar.Selected)
            ? sudoChip ??= Tags.Word(ServerFilesWords.SavedWithSudoChip, ServerFilesWords.SavedWithSudoTip)
            : null;

    /// <summary>A remote file's editor is hooked to the window by what an editor needs of it (its menu, its caret, its zoom) and
    /// nothing a file on this disk has: no tidying on save, no history, no places, no language server. It runs only on the server,
    /// in its terminal (<c>ServerScripts/</c>), never on this computer.</summary>
    void IServerFilesHost.Configure(EditorTab tab)
    {
        CodeEditors.Apply(tab.Editor, Look());
        tab.Editor.ZoomRequested += (_, points) => Zoom(points);
        OfferEditorMenu(tab.Editor);
        modes.Configure(tab);
        tab.RunRequested += selection => RunTab(tab, selection);
        tab.Editor.SelectionChanged += (_, _) => ShowCaret();
        tab.PropertyChanged += (_, _) => ShowProblem();
        tab.ProblemChanged += (_, _) => ShowCaret();
    }

    /// <summary>The server's session the tab in front belongs to, in the status bar; nothing for any other tab.</summary>
    private void ShowServerStatus()
    {
        ServerStatus? status = server.Status(tabBar.Selected);
        serverStatus.Working = status?.Working ?? false;
        serverStatus.Text = status?.Text;
        serverStatus.Tip = status?.Tip ?? ServerFilesWords.Reconnect;
        serverStatus.Changes = status?.CanReconnect ?? false;
    }

    /// <summary>The editor in front, if it is a file on this disk: what the features that work on files read.</summary>
    private EditorTab? ActiveLocal => Active is { IsRemote: false } tab ? tab : null;

    /// <summary>The editors open that are files on this disk.</summary>
    private IEnumerable<EditorTab> LocalEditors => tabBar.All.OfType<EditorTab>().Where(tab => !tab.IsRemote);

    /// <summary>The tabs open but for those on a server, which no local feature reads.</summary>
    private IEnumerable<ITab> LocalTabs => tabBar.All.Where(tab => tab is not ServerPage and not EditorTab { IsRemote: true });

    /// <summary>Whether the tab is on a server: a page, or a file read from one.</summary>
    private static bool IsServer(ITab? tab) => tab is ServerPage or EditorTab { IsRemote: true };

    /// <summary>The banner over a remote file that was refused: save again, read it again, put a backup back.</summary>
    private void ShowRemoteProblem(EditorTab tab) => Notice.Show(tab.Problem, BannerKind.Warning, server.Choices(tab));
}

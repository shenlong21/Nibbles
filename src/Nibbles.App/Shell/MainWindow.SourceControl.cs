using Nibbles.Core.History;
using Avalonia.Controls;
using Nibbles.App.Docking;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Core.Trust;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as source control sees it (<see cref="ISourceControlHost"/>): nothing of Git is done here.</summary>
internal sealed partial class MainWindow : ISourceControlHost
{
    /// <summary>Whether the repository is being read: a test waits on it rather than on time.</summary>
    internal bool ReadingRepository => scm.Reading;

    /// <summary>Source control, which a test gives a Git and a clock of its own.</summary>
    internal SourceControlController SourceControl => scm;

    string? ISourceControlHost.Folder => Folder;

    string ISourceControlHost.Standing => Standing;

    TrustedFolders ISourceControlHost.Trust => owner.Trust;

    Window ISourceControlHost.Owner => this;

    Task<bool> ISourceControlHost.AskTrustAsync() => AskTrustAsync();

    Task<bool> ISourceControlHost.AskTrustForAsync(IReadOnlyList<string> folders, Window over) =>
        owner.FolderTrust.AskForAsync(this, folders, over);

    EditorLook ISourceControlHost.Look => Look();

    EditorTab? ISourceControlHost.ActiveEditor => ActiveLocal;

    IEnumerable<ITab> ISourceControlHost.OpenTabs => LocalTabs;

    bool ISourceControlHost.HasUnsavedEdits => LocalEditors.Any(tab => tab.Dirty);

    void ISourceControlHost.Show(ITab tab) => tabBar.Show(tab);

    void ISourceControlHost.SaveAll() => tabBar.SaveAll();

    void ISourceControlHost.OpenFileAt(string path, int line) => OpenFileAt(path, line);

    void ISourceControlHost.OpenFile(string path) => OpenFile(path);

    void ISourceControlHost.CopyText(string text) => CopyText(text);

    void ISourceControlHost.ShowInFileManager(string path) => ShowInFileManager(path);

    void ISourceControlHost.Say(string text) => StatusBar.Said = text;

    void ISourceControlHost.ShowGitWork(string? words, bool canStop)
    {
        gitStatus.Working = words is not null;
        gitStatus.Text = words;
        gitStatus.Tip = canStop ? GitWords.StopTip : GitWords.StoppingTip;
        gitStatus.Changes = canStop;
    }

    void ISourceControlHost.Refresh() => Refresh();

    void ISourceControlHost.Keep(string path, string text, VersionKind kind) => history.Keep(path, text, kind);

    void ISourceControlHost.KeepFile(string path, VersionKind kind) => history.KeepFile(path, kind);

    DiffTab? ISourceControlHost.ActiveDiff => tabBar.Selected as DiffTab;

    void ISourceControlHost.Redecorate()
    {
        explorer.Redecorate();
        // A commit made since adds to the file's history.
        history.Refresh();
    }

    void ISourceControlHost.OpenFolder(string folder) => ChooseWindow(folder);

    void ISourceControlHost.ShowGitView() => tools.Show(ToolWindowIds.Git);

    void ISourceControlHost.Drop(Control under, string title, string placeholder, IReadOnlyList<Choice> choices) =>
        commandBox.Open(title, placeholder, choices, searchNote: false, under);

    IEnumerable<Choice> ISourceControlHost.GitCommands
    {
        get
        {
            Actions a = actions;
            return new[] { a.StopGit, a.Pull, a.Fetch, a.NewBranch, a.Commit, a.Push, a.StashAll, a.PopStash }
                .Where(action => action.Can())
                .Select(action => new Choice(action.Name, action.Keys ?? string.Empty, action.Run));
        }
    }

    /// <summary>Opens a file in an editor tab, on a line.</summary>
    private void OpenFileAt(string path, int line)
    {
        OpenFile(path);
        if (Active is { } tab && string.Equals(tab.Path, path, Paths.Comparison))
        {
            tab.Go(line, 1, 0);
        }
    }
}

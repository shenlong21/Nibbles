using Nibbles.App.History;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Nibbles.App.SourceControl;
using Passenger.Core;

namespace Nibbles.App.Shell;

/// <summary>The window as Local History sees it (<see cref="IHistoryHost"/>).</summary>
internal sealed partial class MainWindow : IHistoryHost
{
    private readonly HistoryController history;

    EditorTab? IHistoryHost.Current => ActiveLocal;

    EditorLook IHistoryHost.Look => Look();

    IEnumerable<ITab> IHistoryHost.OpenTabs => LocalTabs;

    void IHistoryHost.Show(ITab tab) => tabBar.Show(tab);

    EditorTab? IHistoryHost.Open(string path)
    {
        OpenFile(path);
        return Active is { } tab && Paths.Same(tab.Path, path) ? tab : null;
    }

    void IHistoryHost.ShowSettings(string page, Nibbles.Core.Preferences.Setting<Settings> row) => ShowSettings(page, row);

    void IHistoryHost.Say(string text) => StatusBar.Said = text;

    Git? IHistoryHost.Repository => scm.Repository;

    string? IHistoryHost.GitUnread => scm.Unread;

    void IHistoryHost.RetryGit() => scm.Retry();

    GitWaits? IHistoryHost.GitWaits => scm.Waiting;

    void IHistoryHost.TrustFolder() => UnawaitedWork.Observe(AskTrustAsync());

    void IHistoryHost.ShowCommit(GitCommit commit) => scm.OpenCommit(commit);

    void IHistoryHost.CopyText(string text) => CopyText(text);
}

using Nibbles.App.Explorer;
using Nibbles.App.RecentFiles;

namespace Nibbles.App.Shell;

/// <summary>The window as Recent Files sees it (<see cref="IRecentFilesHost"/>), and what the other features tell it: a file
/// moved or deleted by the Explorer (<see cref="IExplorerHost"/>, in MainWindow.Explorer.cs).</summary>
internal sealed partial class MainWindow : IRecentFilesHost
{
    private readonly RecentFilesController recentFiles;

    /// <summary>The folder's recent files, which the tests read and Go to File puts first.</summary>
    internal RecentFilesController RecentWork => recentFiles;

    string IRecentFilesHost.Folder => Folder;

    string? IRecentFilesHost.FrontPath => ActiveLocal is { IsUntitled: false } tab ? tab.Path : null;

    void IRecentFilesHost.Open(string path) => OpenFile(path);

    void IRecentFilesHost.Offer(string title, string placeholder, IReadOnlyList<Choice> choices, string empty) =>
        commandBox.Open(title, placeholder, choices, searchNote: true, empty: empty);

    /// <summary>Takes up the open folder's recent files from the session, the last folder's left behind.</summary>
    private void LoadRecentFiles() => recentFiles.Load(OwnFolder is { } folder ? Session.For(folder) : null);
}

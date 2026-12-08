using Avalonia.Controls;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as source control sees it (<see cref="ISourceControlHost"/>): nothing of Git is done here.</summary>
internal sealed partial class MainWindow : ISourceControlHost
{
    string ISourceControlHost.Folder => Folder;

    Window ISourceControlHost.Owner => this;

    double ISourceControlHost.FontSize => settings.FontSize;

    EditorTab? ISourceControlHost.ActiveEditor => Active;

    IEnumerable<ITab> ISourceControlHost.OpenTabs => tabBar.All;

    bool ISourceControlHost.HasUnsavedEdits => tabBar.All.OfType<EditorTab>().Any(tab => tab.Dirty);

    void ISourceControlHost.Show(ITab tab) => tabBar.Show(tab);

    void ISourceControlHost.SaveAll() => tabBar.SaveAll();

    void ISourceControlHost.OpenFileAt(string path, int line) => OpenFileAt(path, line);

    void ISourceControlHost.OpenFile(string path) => OpenFile(path);

    void ISourceControlHost.CopyText(string text) => CopyText(text);

    void ISourceControlHost.ShowInFileManager(string path) => ShowInFileManager(path);

    void ISourceControlHost.Say(string text) => StatusBar.Said = text;

    void ISourceControlHost.Refresh() => Refresh();

    void ISourceControlHost.Redecorate() => explorer.Redecorate();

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

using Avalonia.Controls;
using Nibbles.App.SourceControl;
using Nibbles.App.Editors;

namespace Nibbles.App.Shell;

/// <summary>The window as source control sees it (<see cref="ISourceControlHost"/>): nothing of Git is done here.</summary>
internal sealed partial class MainWindow : ISourceControlHost
{
    string ISourceControlHost.Folder => Folder;

    Window ISourceControlHost.Owner => this;

    double ISourceControlHost.FontSize => settings.FontSize;

    EditorTab? ISourceControlHost.ActiveEditor => Active;

    IEnumerable<ITab> ISourceControlHost.OpenTabs => tabs;

    bool ISourceControlHost.HasUnsavedEdits => tabs.OfType<EditorTab>().Any(tab => tab.Dirty);

    void ISourceControlHost.Show(ITab tab)
    {
        if (!tabs.Contains(tab))
        {
            tabs.Add(tab);
        }
        Tabs.SelectedItem = tab;
    }

    void ISourceControlHost.SaveAll() => SaveAll();

    void ISourceControlHost.OpenFileAt(string path, int line) => OpenFileAt(path, line);

    void ISourceControlHost.Say(string text) => PathStatus.Text = text;

    void ISourceControlHost.Refresh() => Refresh();

    void ISourceControlHost.Redecorate() => explorer.Redecorate();

    /// <summary>Opens a file in an editor tab, on a line.</summary>
    private void OpenFileAt(string path, int line)
    {
        OpenFile(path);
        if (Active is { } tab && string.Equals(tab.Path, path, StringComparison.OrdinalIgnoreCase))
        {
            tab.Go(line, 1, 0);
        }
    }
}

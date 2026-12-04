using Avalonia.Controls;
using Nibbles.App.Editors;
using Nibbles.App.Editors.LanguageServers;

namespace Nibbles.App.Shell;

/// <summary>The window as the language servers see it (<see cref="ILanguageServersHost"/>).</summary>
internal sealed partial class MainWindow : ILanguageServersHost
{
    Window ILanguageServersHost.Owner => this;

    string ILanguageServersHost.Folder => Folder;

    EditorTab? ILanguageServersHost.ActiveEditor => Active;

    IEnumerable<ITab> ILanguageServersHost.OpenTabs => tabBar.All;

    void ILanguageServersHost.OpenFile(string path) => OpenFile(path);

    void ILanguageServersHost.Say(string text) => PathStatus.Text = text;

    void ILanguageServersHost.ShowProblem() => ShowProblem();
}

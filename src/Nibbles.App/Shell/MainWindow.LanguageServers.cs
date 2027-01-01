using Avalonia.Controls;
using Nibbles.Editor;
using Nibbles.App.LanguageServers;
using Nibbles.App.Results;
using Nibbles.Core.Trust;
using Passenger.Core;

namespace Nibbles.App.Shell;

/// <summary>The window as the language servers see it (<see cref="ILanguageServersHost"/>).</summary>
internal sealed partial class MainWindow : ILanguageServersHost
{
    Window ILanguageServersHost.Owner => this;

    string? ILanguageServersHost.Folder => Folder;

    TrustedFolders ILanguageServersHost.Trust => owner.Trust;

    void ILanguageServersHost.AskTrust(EditorTab tab) => owner.FolderTrust.Waits(this, tab);

    bool ILanguageServersHost.WaitsUnasked(EditorTab tab) => owner.FolderTrust.WaitsUnasked(tab);

    void ILanguageServersHost.TrustFor(EditorTab tab) => UnawaitedWork.Observe(AskTrustAsync(tab));

    EditorTab? ILanguageServersHost.ActiveEditor => ActiveLocal;

    IEnumerable<ITab> ILanguageServersHost.OpenTabs => LocalTabs;

    void ILanguageServersHost.OpenFile(string path) => OpenFile(path);

    void ILanguageServersHost.Say(string text) => StatusBar.Said = text;

    void ILanguageServersHost.ShowProblem() => ShowProblem();

    void ILanguageServersHost.Jump(Action go) => navigation.Jump(go);

    void ILanguageServersHost.Keep(Found found) => results.Add(found);

    void ILanguageServersHost.Choose(string title, string placeholder, IReadOnlyList<Choice> choices) =>
        commandBox.Open(title, placeholder, choices, searchNote: true);

    void ILanguageServersHost.ShowPopup(PopupBox popup) =>
        Popups.Show(popup, Active?.UnderCaret(Popups));

    void ILanguageServersHost.ClosePopup() => Popups.Close();

    void ILanguageServersHost.OpenAt(string path, int line, int column, int length) => JumpTo(path, line, column, length);
}

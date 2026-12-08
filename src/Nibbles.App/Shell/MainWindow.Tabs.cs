using Avalonia.Controls;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the tab bar sees it (<see cref="ITabsHost"/>).</summary>
internal sealed partial class MainWindow : ITabsHost
{
    Window ITabsHost.Owner => this;

    double ITabsHost.FontSize => settings.EditorSize;

    void ITabsHost.Configure(EditorTab tab)
    {
        tab.Editor.SoftWrap = settings.WordWrap;
        tab.AskedOnSave = () => (settings.TrimOnSave, settings.FinalNewlineOnSave);
        OfferEditorMenu(tab.Editor);
        modes.Configure(tab);
        tab.Editor.SelectionChanged += (_, _) => ShowCaret();
        tab.PropertyChanged += (_, _) => ShowProblem();
        tab.RunRequested += selection => terminal.Run(tab, selection);
        tab.FileRequested += OpenFile;
        tab.ProblemChanged += (_, _) => ShowCaret();
    }

    void ITabsHost.Opened(EditorTab tab)
    {
        history.Watch(tab);
        tab.ChangePressed += line => scm.ShowChange(tab, line);
        problems.Watch(tab);
        languageServers.Attach(tab);
    }

    void ITabsHost.ShowActive() => ShowActive();

    void ITabsHost.Say(string text) => StatusBar.Said = text;

    void ITabsHost.Drop(Control under, string placeholder, IReadOnlyList<Choice> choices) =>
        commandBox.Open(placeholder, choices, searchNote: false, under);
}

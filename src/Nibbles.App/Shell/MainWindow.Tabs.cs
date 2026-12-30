using Avalonia.Controls;
using Nibbles.Core.Files;
using Nibbles.Editor;

namespace Nibbles.App.Shell;

/// <summary>The window as the tab bar sees it (<see cref="ITabsHost"/>).</summary>
internal sealed partial class MainWindow : ITabsHost
{
    Window ITabsHost.Owner => this;

    string? ITabsHost.UntitledPlace => Folder;

    // Untitled files of a Nibbles that keeps nothing could be lost, or clash with the running one's.
    string? ITabsHost.NoUntitled => owner.KeptNothing;

    bool ITabsHost.HeldElsewhere(string path) => owner.HeldElsewhere(this, path);

    double ITabsHost.FontSize => settings.EditorSize;

    void ITabsHost.Configure(EditorTab tab)
    {
        CodeEditors.Apply(tab.Editor, Look());
        tab.Editor.ZoomRequested += (_, points) => Zoom(points);
        tab.AskedOnSave = () => (settings.TrimOnSave, settings.FinalNewlineOnSave);
        OfferEditorMenu(tab.Editor);
        modes.Configure(tab);
        navigation.Watch(tab);
        tab.Editor.SelectionChanged += (_, _) => ShowCaret();
        tab.PropertyChanged += (_, _) => ShowProblem();
        tab.RunRequested += selection => RunTab(tab, selection);
        tab.FileRequested += OpenFile;
        tab.ProblemChanged += (_, _) => ShowCaret();
    }

    /// <summary>Asks for a place to keep an untitled file; a test gives another way to answer.</summary>
    internal Func<string, Task<string?>>? SavePicker { get; set; }

    async Task<string?> ITabsHost.PickSavePath(string suggestedName)
    {
        if (SavePicker is { } answer)
        {
            return await answer(suggestedName);
        }
        // Typed, from the folder being worked in, rather than picked through the system's dialog.
        return await Dialogs.SavePathAsync(this, "Save As", $"{Standing.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)}{Path.DirectorySeparatorChar}",
            typed => SavePlace.Of(Standing, typed, $"{suggestedName}.txt"), typed => PathChoices.Of(Standing, typed));
    }

    void ITabsHost.Opened(EditorTab tab)
    {
        if (!tab.IsUntitled)
        {
            // Local History is of a file kept somewhere, not of the text of one not yet named.
            history.Watch(tab);
        }
        tab.ChangePressed += line => scm.ShowChange(tab, line);
        problems.Watch(tab);
        bookmarks.Watch(tab);
        languageServers.Attach(tab);
    }

    void ITabsHost.EndTerminal(Terminals.TerminalHandle handle) => terminal.End(handle);

    void ITabsHost.ShowActive() => ShowActive();

    void ITabsHost.Say(string text) => StatusBar.Said = text;

    void ITabsHost.Drop(Control under, string title, string placeholder, IReadOnlyList<Choice> choices) =>
        commandBox.Open(title, placeholder, choices, searchNote: false, under);
}

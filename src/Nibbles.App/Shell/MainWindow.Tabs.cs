using Avalonia.Controls;
using Avalonia.Platform.Storage;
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

    /// <summary>Asks for a place to keep an untitled file; a test gives another way to answer.</summary>
    internal Func<string, Task<string?>>? SavePicker { get; set; }

    async Task<string?> ITabsHost.PickSavePath(string suggestedName)
    {
        if (SavePicker is { } answer)
        {
            return await answer(suggestedName);
        }
        IStorageFile? picked = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save As",
            SuggestedFileName = $"{suggestedName}.txt",
            SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(Folder),
            ShowOverwritePrompt = true,
        });
        return picked?.TryGetLocalPath();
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
        languageServers.Attach(tab);
    }

    void ITabsHost.ShowActive() => ShowActive();

    void ITabsHost.Say(string text) => StatusBar.Said = text;

    void ITabsHost.Drop(Control under, string placeholder, IReadOnlyList<Choice> choices) =>
        commandBox.Open(placeholder, choices, searchNote: false, under);
}

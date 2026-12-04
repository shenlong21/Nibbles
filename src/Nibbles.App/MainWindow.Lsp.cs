using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Nibbles.Core;
using Nibbles.Core.Lsp;
using Nibbles.App.Editors;
using Nibbles.App.Editors.LanguageServers;

namespace Nibbles.App;

/// <summary>The window's side of the language servers: installing one, and the jumps and edits they make possible.</summary>
internal sealed partial class MainWindow
{
    private readonly LspHub languageServers = new();

    /// <summary>Lets a server put a question to the user: it is shown over the window, with the answers the server offers.</summary>
    private void ConnectServerQuestions() =>
        languageServers.Asked = (message, actions) => Dispatcher.UIThread.InvokeAsync(() =>
            actions.Count == 0
                ? Task.FromResult<string?>(null)
                : Dialogs.ChooseAsync(this, "Language server", message, actions));

    /// <summary>The notice for a missing language server: what it adds, with the choice to install it or not now.</summary>
    private bool ShowServerNotice(EditorTab? tab)
    {
        if (tab?.ServerNotice is not { } text)
        {
            return false;
        }
        if (tab.MissingServer is { } kind)
        {
            Notice.Show(text, BannerKind.Notice,
                ("Install…", () => _ = InstallServerAsync(kind)),
                ("Not now", tab.DeclineServer));
        }
        else
        {
            Notice.Show(text, BannerKind.Warning);
        }
        return true;
    }

    private readonly HashSet<string> installing = [];

    private async Task InstallServerAsync(LspServerKind kind)
    {
        if (installing.Contains(kind.Id))
        {
            return;
        }
        installing.Add(kind.Id);
        try
        {
            await InstallAsync(kind);
        }
        finally
        {
            installing.Remove(kind.Id);
        }
    }

    private async Task InstallAsync(LspServerKind kind)
    {
        if (!await Dialogs.ConfirmAsync(this, $"Install {kind.Name}", kind.InstallNote, "Install"))
        {
            return;
        }
        Progress<string> progress = new(said => PathStatus.Text = said);
        try
        {
            await kind.InstallAsync(progress, CancellationToken.None);
        }
        catch (Exception failed) when (failed is IOException or HttpRequestException or InvalidDataException or UnauthorizedAccessException)
        {
            PathStatus.Text = $"Could not install {kind.Name}: {failed.Message}";
            await Dialogs.TellAsync(this, $"Could not install {kind.Name}", failed.Message);
            return;
        }
        PathStatus.Text = $"{kind.Name} is installed.";
        languageServers.Forget(kind);
        foreach (EditorTab tab in tabs.OfType<EditorTab>().Where(tab => tab.Language?.Kind == kind))
        {
            tab.RestartLanguage(languageServers, Folder);
        }
        ShowProblem();
    }

    private async void GoToDefinition()
    {
        if (Active is not { } tab)
        {
            return;
        }
        try
        {
            IReadOnlyList<LspLocation> found = await tab.DefinitionsAsync();
            if (found.Count == 0)
            {
                PathStatus.Text = tab.Language is { State: LspState.Ready } ? "No definition found." : "No language server for this file.";
                return;
            }
            LspLocation place = found[0];
            OpenFile(place.Path);
            if (Active is { } target && string.Equals(target.Path, place.Path, StringComparison.OrdinalIgnoreCase))
            {
                target.GoToOffset(target.Language?.OffsetAt(place.Range.Start)
                    ?? OffsetOf(target, place.Range.Start));
            }
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            PathStatus.Text = $"The language server could not say: {failed.Message}";
        }
    }

    private static int OffsetOf(EditorTab tab, LspPosition position)
    {
        var document = tab.Editor.Document;
        var line = document.GetLineByNumber(Math.Clamp(position.Line + 1, 1, document.LineCount));
        return line.Offset + Math.Clamp(position.Character, 0, line.Length);
    }

    private async void RenameSymbol()
    {
        if (Active is not { Language.State: LspState.Ready } tab)
        {
            PathStatus.Text = "No language server for this file.";
            return;
        }
        string word = tab.WordAtCaret();
        if (word.Length == 0 || await Dialogs.AskAsync(this, "Rename Symbol", word) is not { Length: > 0 } name || name == word)
        {
            return;
        }
        try
        {
            IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>> byFile = await tab.RenameEditsAsync(name);
            if (byFile.Count == 0)
            {
                PathStatus.Text = "The language server could not rename this.";
                return;
            }
            foreach ((string path, IReadOnlyList<LspTextEdit> edits) in byFile)
            {
                ApplyEdits(path, edits);
            }
            PathStatus.Text = $"Renamed to {name} in {byFile.Count} file{(byFile.Count == 1 ? string.Empty : "s")}.";
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            PathStatus.Text = $"Could not rename: {failed.Message}";
        }
    }

    /// <summary>Puts a file's edits into its open tab (one step to undo), or into the file on disk where it is not open.</summary>
    private void ApplyEdits(string path, IReadOnlyList<LspTextEdit> edits)
    {
        EditorTab? open = tabs.OfType<EditorTab>().FirstOrDefault(t => string.Equals(t.Path, path, StringComparison.OrdinalIgnoreCase));
        if (open is not null)
        {
            LspEdits.Apply(open.Editor.Document, edits);
            return;
        }
        (TextFile file, string text) = TextFile.Load(path);
        file.Save(LspText.Apply(text, edits));
    }

    /// <summary>Lays the file out: JSON by Nibbles' own formatter, any other by its language server.</summary>
    private async void FormatDocument()
    {
        if (Active is not { } tab)
        {
            return;
        }
        if (tab.IsJson)
        {
            tab.FormatJson();
            return;
        }
        try
        {
            if (!await tab.FormatByServerAsync())
            {
                PathStatus.Text = "No formatter for this file.";
            }
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            PathStatus.Text = $"Could not format: {failed.Message}";
        }
    }

    /// <summary>Whether a failure is the language server's, or of the files it names: told in the status bar, never allowed to end the window.</summary>
    private static bool IsServerFault(Exception failed) => failed is not OutOfMemoryException;

    private void RestartServersFor(EditorTab tab) => tab.AttachLanguage(languageServers, Folder);

    private void OnServerKey(KeyEventArgs e, out bool handled)
    {
        handled = true;
        switch (e.Key)
        {
            case Key.F12 when e.KeyModifiers == KeyModifiers.None:
                GoToDefinition();
                break;
            case Key.F2 when e.KeyModifiers == KeyModifiers.None && e.Source is AvaloniaEdit.Editing.TextArea:
                RenameSymbol();
                break;
            case Key.Space when e.KeyModifiers == KeyModifiers.Control:
                Active?.Complete();
                break;
            default:
                handled = false;
                break;
        }
    }
}

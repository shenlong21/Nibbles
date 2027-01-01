using System.ComponentModel;
using Avalonia.Input;
using Avalonia.Threading;
using Nibbles.Core.Files;
using Nibbles.App.FolderTrust;
using Nibbles.Core.Lsp;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;

namespace Nibbles.App.LanguageServers;

/// <summary>The language servers as the window uses them: starting one for an editor, offering to install a missing one,
/// putting a server's questions to the person, and the jumps and edits a server makes possible (Go to Definition, Rename
/// Symbol, Format Document) with their keys.</summary>
internal sealed partial class LanguageServersController : IDisposable
{
    private readonly LspHub languageServers;
    private readonly ILanguageServersHost host;
    private readonly Banner notice;

    /// <summary>Cancelled with the window: an install under way is ended, and what it made so far removed.</summary>
    private readonly CancellationTokenSource closing = new();

    public LanguageServersController(ILanguageServersHost host, Banner notice)
    {
        this.host = host;
        this.notice = notice;
        languageServers = new LspHub(host.Trust);
        // Lets a server put a question to the person: it is shown over the window, with the answers the server offers.
        languageServers.Asked = (message, actions) => Dispatcher.UIThread.InvokeAsync(() =>
            actions.Count == 0
                ? Task.FromResult<string?>(null)
                : Dialogs.ChooseAsync(host.Owner, "Language server", message, actions));
    }

    /// <summary>The window's running servers, which a test stands its own in.</summary>
    internal LspHub Hub => languageServers;

    public void Dispose()
    {
        closing.Cancel();
        languageServers.Dispose();
    }

    /// <summary>Starts, or joins, the language server for an editor's file.</summary>
    public void Attach(EditorTab tab)
    {
        tab.AttachLanguage(languageServers, host.Folder);
        // Once a tab: it hears each server it is given from here on.
        tab.PropertyChanged += Heard;
    }

    /// <summary>Starts a tab's server again, after trust was given.</summary>
    public void Restart(EditorTab tab) => tab.RestartLanguage(languageServers, host.Folder);

    /// <summary>Starts again the servers that waited for trust; each that still may not run says so again.</summary>
    public void RestartUntrusted()
    {
        foreach (EditorTab tab in host.OpenTabs.OfType<EditorTab>().Where(tab => tab.Language is { State: LspState.Untrusted }).ToList())
        {
            Restart(tab);
        }
    }

    private void Heard(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorTab.ServerNotice) && sender is EditorTab { Language.State: LspState.Untrusted } tab)
        {
            host.AskTrust(tab);
        }
    }

    /// <summary>The window has been given a folder: each open file's server starts again with it as its root.</summary>
    public void Reroot()
    {
        foreach (EditorTab tab in host.OpenTabs.OfType<EditorTab>())
        {
            tab.RestartLanguage(languageServers, host.Folder, moved: true);
        }
    }

    /// <summary>The notices of a waiting server put away for this run, by server and the folder it would be started
    /// for.</summary>
    private static readonly HashSet<string> PutAway = new(Paths.Comparer);

    /// <summary>The notice for a server that waits for trust, with the choice to answer or not now.</summary>
    private bool ShowWaiting(EditorTab tab)
    {
        if (tab.Language is not { State: LspState.Untrusted } server || !host.WaitsUnasked(tab))
        {
            return false;
        }
        string key = $"{server.Kind.Id}|{host.Folder ?? Path.GetDirectoryName(tab.Path)}";
        if (PutAway.Contains(key))
        {
            return false;
        }
        notice.Show(FolderTrustWords.ServerWaits(server.Kind.Name, Languages.Extension(tab.Path)), BannerKind.Notice,
            (FolderTrustWords.Ask, () => host.TrustFor(tab)),
            (FolderTrustWords.NotNow, () =>
            {
                PutAway.Add(key);
                host.ShowProblem();
            }));
        return true;
    }

    /// <summary>The notice for a language server that is missing (what it adds, with the choice to install it or not now) or
    /// waits for trust.</summary>
    public bool ShowNotice(EditorTab? tab)
    {
        if (tab is not null && ShowWaiting(tab))
        {
            return true;
        }
        if (tab?.ServerNotice is not { } text)
        {
            return false;
        }
        if (tab.MissingServer is { } kind)
        {
            notice.Show(text, BannerKind.Notice,
                ("Install…", () => _ = InstallServerAsync(kind)),
                ("Not now", tab.DeclineServer));
        }
        else
        {
            notice.Show(text, BannerKind.Warning);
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
        if (!await Dialogs.ConfirmAsync(host.Owner, $"Install {kind.Name}", kind.InstallNote, "Install"))
        {
            return;
        }
        Progress<string> progress = new(host.Say);
        try
        {
            await kind.InstallAsync(progress, host.Folder, closing.Token);
        }
        catch (OperationCanceledException) when (closing.IsCancellationRequested)
        {
            return;
        }
        catch (Exception failed) when (failed is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            host.Say($"Could not install {kind.Name}.");
            await Dialogs.TellAsync(host.Owner, $"Could not install {kind.Name}", failed.Message);
            return;
        }
        host.Say($"{kind.Name} is installed.");
        languageServers.Forget(kind);
        foreach (EditorTab tab in host.OpenTabs.OfType<EditorTab>().Where(tab => tab.Language?.Kind == kind))
        {
            tab.RestartLanguage(languageServers, host.Folder);
        }
        host.ShowProblem();
    }

    public async void GoToDefinition()
    {
        if (host.ActiveEditor is not { } tab)
        {
            return;
        }
        try
        {
            IReadOnlyList<LspLocation> found = await tab.DefinitionsAsync();
            if (found.Count == 0)
            {
                host.Say(tab.Language is { State: LspState.Ready } ? "No definition found." : "No language server for this file.");
                return;
            }
            LspLocation place = found[0];
            host.Jump(() =>
            {
                host.OpenFile(place.Path);
                if (host.ActiveEditor is { } target && string.Equals(target.Path, place.Path, Paths.Comparison))
                {
                    target.GoToOffset(target.Language?.OffsetAt(place.Range.Start)
                        ?? OffsetOf(target, place.Range.Start));
                }
            });
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"The language server could not say: {failed.Message}");
        }
    }

    private static int OffsetOf(EditorTab tab, LspPosition position)
    {
        return LspEdits.Offset(tab.Editor.Document.Snapshot, position);
    }

    public async void RenameSymbol()
    {
        if (host.ActiveEditor is not { Language.State: LspState.Ready } tab)
        {
            host.Say("No language server for this file.");
            return;
        }
        string word = tab.WordAtCaret();
        if (word.Length == 0 || await Dialogs.AskAsync(host.Owner, "Rename Symbol", word) is not { Length: > 0 } name || name == word)
        {
            return;
        }
        try
        {
            IReadOnlyDictionary<string, IReadOnlyList<LspTextEdit>> byFile = await tab.RenameEditsAsync(name);
            if (byFile.Count == 0)
            {
                host.Say("The language server could not rename this.");
                return;
            }
            foreach ((string path, IReadOnlyList<LspTextEdit> edits) in byFile)
            {
                ApplyEdits(path, edits);
            }
            host.Say($"Renamed to {name} in {byFile.Count} file{(byFile.Count == 1 ? string.Empty : "s")}.");
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"Could not rename: {failed.Message}");
        }
    }

    /// <summary>Puts a file's edits into its open tab (one step to undo), or into the file on disk where it is not open.</summary>
    private void ApplyEdits(string path, IReadOnlyList<LspTextEdit> edits)
    {
        EditorTab? open = host.OpenTabs.OfType<EditorTab>().FirstOrDefault(t => string.Equals(t.Path, path, Paths.Comparison));
        if (open is not null)
        {
            LspEdits.Apply(open.Editor, edits);
            return;
        }
        (TextFile file, string text) = TextFile.Load(path);
        file.Save(LspText.Apply(text, edits));
    }

    /// <summary>Lays the file out: JSON by Nibbles' own formatter, any other by its language server.</summary>
    public async void FormatDocument()
    {
        if (host.ActiveEditor is not { } tab)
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
                host.Say("No formatter for this file.");
            }
        }
        catch (Exception failed) when (IsServerFault(failed))
        {
            host.Say($"Could not format: {failed.Message}");
        }
    }

    /// <summary>Whether a failure is the language server's, or of the files it names: told in the status bar, never allowed to end the window.</summary>
    private static bool IsServerFault(Exception failed) => failed is not OutOfMemoryException;

    /// <summary>The servers' keys: F12 to a definition, F2 in the text to rename, Ctrl+Space to complete.</summary>
    public void OnKey(KeyEventArgs e, out bool handled)
    {
        handled = true;
        switch (e.Key)
        {
            case Key.F12 when e.KeyModifiers == KeyModifiers.None:
                GoToDefinition();
                break;
            case Key.F2 when e.KeyModifiers == KeyModifiers.None && e.Source is Passenger.Editor.CodeEditor:
                RenameSymbol();
                break;
            case Key.Space when e.KeyModifiers == KeyModifiers.Control:
                host.ActiveEditor?.Complete();
                break;
            default:
                handled = false;
                break;
        }
    }
}

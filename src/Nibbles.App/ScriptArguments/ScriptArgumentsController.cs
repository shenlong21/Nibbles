using Nibbles.Core.Features;
using Nibbles.Core.Scripts;
using Nibbles.Editor;

namespace Nibbles.App.ScriptArguments;

/// <summary>A script that can be given arguments: what they are kept under, its name, and the shell whose rules its line
/// follows.</summary>
internal sealed record ScriptTarget(ScriptKey Key, string Name, ShellType Shell);

/// <summary>
/// The arguments of the scripts, local and on a server, kept for each while the window is open: the line asked, the notice
/// that shows it and its Clear. While the feature is off it answers that none are set (<see cref="Of(ScriptKey)"/>), and goes
/// on following renames and deletes, so nothing comes back on the wrong file when it is turned on again.
/// </summary>
internal sealed class ScriptArgumentsController
{
    private readonly IScriptArgumentsHost host;
    private readonly ArgumentStore store = new();

    public ScriptArgumentsController(IScriptArgumentsHost host)
    {
        this.host = host;
        store.Changed += Show;
        AppFeatures.ScriptArguments.Changed += Show;
        // The feature lives as long as the app: the window would never be freed.
        host.Owner.Closed += (_, _) => AppFeatures.ScriptArguments.Changed -= Show;
    }

    /// <summary>A test's hook: answers the arguments' dialog (the arguments set now; the new line, or null for Cancel) in place
    /// of it.</summary>
    internal Func<string, Task<string?>>? ArgumentsAnswer { get; set; }

    /// <summary>The script a tab is: a server's, as the window knows it, or a local file that a shell here runs.</summary>
    public ScriptTarget? TargetOf(EditorTab? tab)
    {
        if (tab is null)
        {
            return null;
        }
        if (tab.IsRemote)
        {
            return host.ServerTarget(tab);
        }
        return Shells.ForScript(tab.Path) is { } shell ? new ScriptTarget(ScriptKey.Local(tab.Path), tab.Name, shell) : null;
    }

    /// <summary>The arguments a script runs with, as typed; null where none are set or the feature is off.</summary>
    public string? Of(ScriptKey key) => AppFeatures.ScriptArguments.IsOn ? store.Of(key) : null;

    /// <summary>The arguments the script of a tab runs with; null for a tab that is none.</summary>
    public string? Of(EditorTab? tab) => TargetOf(tab) is { } target ? Of(target.Key) : null;

    /// <summary>Asks the arguments of the script of a tab; the path bar's button and Set Script Arguments run it.</summary>
    public Task SetAsync(EditorTab tab) => TargetOf(tab) is { } target ? AskAsync(target) : Task.CompletedTask;

    /// <summary>Asks a script's arguments in one line, the ones set now to begin with, all selected. A line its shell cannot be
    /// given is refused under the box; an empty line clears them.</summary>
    public async Task AskAsync(ScriptTarget target)
    {
        string now = store.Of(target.Key) ?? string.Empty;
        string? typed = ArgumentsAnswer is { } answer
            ? await answer(now)
            : await Dialogs.AskAsync(host.Owner, ScriptArgumentsWords.DialogTitle(target.Name), now,
                line => Shells.CheckArguments(target.Shell, line), wholeSelected: true);
        if (typed is not null)
        {
            store.Set(target.Key, typed);
        }
    }

    /// <summary>The notice over the editor while the script of a tab runs with arguments: its words and what Clear does.</summary>
    public (string Text, Action Clear)? Notice(EditorTab? tab) =>
        TargetOf(tab) is { } target && Of(target.Key) is { } set
            ? (ScriptArgumentsWords.RunsWith(set), () => store.Clear(target.Key))
            : null;

    /// <summary>The scripts of a server that have arguments.</summary>
    public IReadOnlyList<ScriptKey> KeysOf(Guid connection) => store.KeysOf(connection);

    /// <summary>One script's arguments go to another's name.</summary>
    public void Move(ScriptKey from, ScriptKey to) => store.Move(from, to);

    /// <summary>A local file or folder was renamed or moved.</summary>
    public void Moved(string from, string to) => store.Moved(from, to);

    /// <summary>A local file or folder was deleted.</summary>
    public void Removed(string path) => store.Removed(path);

    private void Show() => host.ShowArgumentsNotice();
}


using Nibbles.App.Terminals;
using Nibbles.Core.Files;

namespace Nibbles.App.Shell;

/// <summary>Go to File, Find in Files and the command palette.</summary>
internal sealed partial class MainWindow
{
    private const int MostFiles = 20000;
    private CancellationTokenSource? listing;
    private Palette commandBox = null!;

    private void StartCommands()
    {
        commandBox = new Palette(Popups);
        ProjectButton.Click += (_, _) => ShowProjects();
        commandBox.Closed += picked =>
        {
            listing?.Cancel();
            if (!picked)
            {
                Active?.Focus();
            }
        };
    }

    private async void GoToFile()
    {
        listing?.Cancel();
        listing = new CancellationTokenSource();
        CancellationToken cancel = listing.Token;
        string folder = Folder;
        commandBox.Open("Go to file", [], searchNote: true);
        try
        {
            List<string> files = await Task.Run(() => Workspace.Find(folder, string.Empty, cancel)
                .Take(MostFiles)
                .Select(file => Path.GetRelativePath(folder, file))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList(), cancel);
            if (!cancel.IsCancellationRequested)
            {
                commandBox.Offer([.. files.Select(file => new Choice(
                    Path.GetFileName(file),
                    Path.GetDirectoryName(file) ?? string.Empty,
                    () => OpenFile(Path.Combine(folder, file))))]);
            }
        }
        catch (OperationCanceledException)
        {
            // The box was closed.
        }
        catch (IOException failed)
        {
            StatusBar.Said = failed.Message;
        }
    }

    /// <summary>The command palette: every command that can run now (<see cref="Actions"/>), with its keys, then the choices
    /// that change with the window (appearance, theme, where a terminal stands, a saved connection).</summary>
    private void ShowCommands()
    {
        List<Choice> commands =
        [
            .. actions.All.Where(action => action.Can()).Select(action => new Choice(action.Palette ?? action.Name, action.Keys ?? string.Empty, action.Run)),
            new("Appearance: Follow Windows", string.Empty, () => SetAppearance("System")),
            new("Appearance: Dark", string.Empty, () => SetAppearance("Dark")),
            new("Appearance: Light", string.Empty, () => SetAppearance("Light")),
            .. Themes.Palettes.Select(palette => new Choice($"Theme: {palette.Name}", palette.Description, () => SetTheme(palette.Name))),
        ];
        if (tabBar.Selected is TerminalTab shown)
        {
            commands.Add(new("Terminal: Move to Panel", string.Empty, () => MoveToPanel(shown)));
        }
        else if (Terminals.Current is { } current)
        {
            commands.Add(new("Terminal: Move to Editor Area", string.Empty, () => MoveToEditor(current)));
        }
        commands.AddRange(connections.Saved().Select(server => new Choice($"Connect: {server.Name}", server.Address, () => connections.Connect(server))));
        commandBox.Open("Type a command", commands, searchNote: false);
    }

    /// <summary>The project button's drop-down: opening something, then the folders lately open, narrowed by typing.</summary>
    private void ShowProjects()
    {
        Actions a = actions;
        List<Choice> choices =
        [
            .. new[] { a.OpenFolder, a.OpenFile, a.NewWindow }.Select(action => new Choice(action.Name, action.Keys ?? string.Empty, action.Run)),
        ];
        choices.AddRange(RecentFolders().Select((folder, index) =>
        {
            string trimmed = Path.TrimEndingDirectorySeparator(folder);
            return new Choice(Path.GetFileName(trimmed) is { Length: > 0 } name ? name : folder,
                Path.GetDirectoryName(trimmed) ?? string.Empty, () => OpenFolderAt(folder))
            {
                Apart = index == 0,
            };
        }));
        commandBox.Open("Search folders", choices, searchNote: true, ProjectButton);
    }

    private void FindInFiles()
    {
        // What is selected on one line is most likely what to look for.
        string? selected = Active?.Selection is { } text && !text.Contains('\n') ? text : null;
        search.Start(selected);
    }
}

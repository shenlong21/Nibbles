
using Nibbles.App.ServerFiles;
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
        AddHandler(KeyUpEvent, (_, e) =>
        {
            if (commandBox.Switching && e.Key is Avalonia.Input.Key.LeftCtrl or Avalonia.Input.Key.RightCtrl)
            {
                e.Handled = true;
                commandBox.PickChosen();
            }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        commandBox.Closed += picked =>
        {
            listing?.Cancel();
            if (!picked)
            {
                Active?.Focus();
            }
        };
    }

    /// <summary>Ctrl+Tab: the open tabs, the last used first. Held, each Tab moves on; let go, the chosen one comes
    /// forward.</summary>
    private void SwitchTab(int by)
    {
        if (commandBox.Switching)
        {
            commandBox.Step(by);
        }
        else if (tabBar.Count > 1)
        {
            commandBox.Switch([.. tabBar.Recent.Select(tab => new Choice(tab.Title, TabsController.Hint(tab), () => tabBar.Show(tab)))], by);
        }
    }

    private void GoToFile() => PickFile("Go to File", OpenFile);

    /// <summary>Drops the Go to File list under <paramref name="title"/>, and hands the full path of the file chosen to
    /// <paramref name="then"/>: Go to File opens it, Compare With… compares with it.</summary>
    internal async void PickFile(string title, Action<string> then)
    {
        listing?.Cancel();
        listing = new CancellationTokenSource();
        CancellationToken cancel = listing.Token;
        if (Folder is not { } folder)
        {
            return;
        }
        commandBox.Open(title, "Go to file", [], searchNote: true);
        try
        {
            List<string> files = await Task.Run(() => Workspace.Find(folder, string.Empty, cancel)
                .Take(MostFiles)
                .Select(file => Path.GetRelativePath(folder, file))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList(), cancel);
            if (!cancel.IsCancellationRequested)
            {
                // The files lately used stand first, so the way back to one is a press or two.
                List<string> lately = [.. recentFiles.Lately()];
                HashSet<string> first = new(lately, Paths.Comparer);
                commandBox.Offer([.. lately.Concat(files.Where(file => !first.Contains(file))).Select(file => new Choice(
                    Path.GetFileName(file),
                    Path.GetDirectoryName(file) ?? string.Empty,
                    () => then(Path.Combine(folder, file)))
                {
                    Icon = FileLook.File(file),
                })]);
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
        commands.AddRange(connections.Saved().Select(saved => new Choice($"Connect: {saved.Name}", saved.Address, () => connections.Connect(saved))));
        commands.AddRange(connections.Saved().Select(saved => new Choice($"{ServerFilesWords.ExploreFiles}: {saved.Name}", saved.Address, () => server.Explore(saved))));
        commandBox.Open("Commands", "Type a command", LastRunFirst(commands), searchNote: false);
    }

    /// <summary>The commands with those last run from here first, the rest set apart under them in their own order.</summary>
    private List<Choice> LastRunFirst(IEnumerable<Choice> commands)
    {
        List<Choice> all = [.. commands.Select(command => command with
        {
            Pick = () =>
            {
                Session.Ran(command.Name);
                command.Pick();
            },
        })];
        List<Choice> ran = [.. Session.Commands.Select(name => all.Find(command => command.Name == name)).OfType<Choice>()];
        List<Choice> rest = [.. all.Except(ran)];
        if (ran.Count > 0 && rest.Count > 0)
        {
            rest[0] = rest[0] with { Apart = true };
        }
        return [.. ran, .. rest];
    }

    /// <summary>The project button's drop-down: opening something, then the folders lately open, narrowed by typing.</summary>
    private void ShowProjects()
    {
        Actions a = actions;
        List<Choice> choices =
        [
            .. new[] { a.OpenFolder, a.OpenFile, a.Clone, a.NewWindow }.Select(action => new Choice(action.Name, action.Keys ?? string.Empty, action.Run)),
        ];
        choices.AddRange(RecentFolders().Select((folder, index) =>
        {
            string trimmed = Path.TrimEndingDirectorySeparator(folder);
            return new Choice(Path.GetFileName(trimmed) is { Length: > 0 } name ? name : folder,
                Path.GetDirectoryName(trimmed) ?? string.Empty, () => ChooseWindow(folder))
            {
                Apart = index == 0,
            };
        }));
        commandBox.Open("Recent Folders", "Search folders", choices, searchNote: true, ProjectButton);
    }

    private void FindInFiles(bool replace)
    {
        // What is selected on one line is most likely what to look for.
        string? selected = Active?.Selection is { } text && !text.Contains('\n') ? text : null;
        search.Start(selected, replace: replace);
    }
}

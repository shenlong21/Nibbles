using Avalonia.Controls;
using Avalonia.Interactivity;
using Nibbles.Editor.LanguageServers;

using Nibbles.App.Terminals;
using Nibbles.Core.Files;
using Nibbles.Core.Scripts;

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
            PathStatus.Text = failed.Message;
        }
    }

    private void ShowCommands()
    {
        RoutedEventArgs none = new();
        List<Choice> commands =
        [
            new("Go to File…", "Ctrl+P", GoToFile),
            new("Find in Files", Shortcuts.FindInFiles, FindInFiles),
            new("Open Folder…", "Ctrl+K", () => OnOpenFolder(this, none)),
            new("Open File…", "Ctrl+O", () => OnOpenFile(this, none)),
            new("Save", "Ctrl+S", () => Active?.Save()),
            new("Close Tab", "Ctrl+W", () => tabBar.Close(tabBar.Selected)),
            new("Toggle Side Panel", "Ctrl+B", () => ShowSidePanel(!SidePanel.IsVisible)),
            new("Toggle Terminal", "Ctrl+`", terminal.Toggle),
            new("New PowerShell Terminal", "Ctrl+Shift+`", () => terminal.New(ShellType.PowerShell)),
            new("New Git Bash Terminal", string.Empty, () => terminal.New(ShellType.GitBash)),
            new("Show Explorer", "Ctrl+Shift+E", () => ShowView(ExplorerStrip)),
            new("Show Git", "Ctrl+Shift+G", () => ShowView(GitStrip)),
            new("Appearance: Follow Windows", string.Empty, () => SetAppearance("System")),
            new("Appearance: Dark", string.Empty, () => SetAppearance("Dark")),
            new("Appearance: Light", string.Empty, () => SetAppearance("Light")),
            .. Themes.Palettes.Select(palette => new Choice($"Theme: {palette.Name}", palette.Description, () => SetTheme(palette.Name))),
            new("Settings…", "Ctrl+,", ShowSettings),
            new("Go to Line…", "Ctrl+G", GoToLine),
            new("New Window", "Ctrl+Shift+N", NewWindow),
        ];
        if (Active is { } tab && Shells.ForScript(tab.Path) is not null)
        {
            commands.Insert(0, new("Run Script or Selection", string.Empty, () => terminal.Run(tab, tab.Selection)));
        }
        if (scm.Repository is not null && scm.Status is { } status)
        {
            commands.Add(new("Git: Fetch", string.Empty, () => scm.Run(repository => repository.FetchAsync(), false)));
            commands.Add(new("Git: Pull", string.Empty, () => scm.Run(repository => repository.PullAsync(), true)));
            commands.Add(new("Git: Push", string.Empty, () => scm.Run(repository => repository.PushAsync(status), false)));
            commands.Add(new("Git: Stash All Changes", string.Empty, () => scm.Run(repository => repository.StashAsync(string.Empty), true)));
            if (scm.Stashes is [var latest, ..])
            {
                commands.Add(new("Git: Pop Latest Stash", string.Empty, () => scm.Run(repository => repository.PopAsync(latest), true)));
            }
        }
        if (Active?.IsMarkdown == true)
        {
            commands.Insert(0, new("Markdown: Toggle Preview", "Ctrl+Shift+V", TogglePreview));
        }
        if (Active is { IsJson: true } json)
        {
            commands.Insert(0, new("JSON: Format Document", Shortcuts.FormatDocument, json.FormatJson));
        }
        if (Active is { Language.State: LspState.Ready })
        {
            commands.Insert(0, new("Go to Definition", Shortcuts.GoToDefinition, languageServers.GoToDefinition));
            commands.Insert(1, new("Rename Symbol…", Shortcuts.RenameSymbol, languageServers.RenameSymbol));
            commands.Insert(2, new("Format Document", Shortcuts.FormatDocument, languageServers.FormatDocument));
        }
        if (tabBar.CanReopen)
        {
            commands.Add(new("Reopen Closed Tab", "Ctrl+Shift+T", tabBar.ReopenClosed));
        }
        if (tabBar.Selected is TerminalTab shown)
        {
            commands.Add(new("Terminal: Move to Panel", string.Empty, () => MoveToPanel(shown)));
        }
        else if (Terminals.Current is { } current)
        {
            commands.Add(new("Terminal: Move to Editor Area", string.Empty, () => MoveToEditor(current)));
        }
        commands.Add(new("Show Connections", string.Empty, () => ShowView(ConnectionsStrip)));
        commands.AddRange(connections.Saved().Select(server => new Choice($"Connect: {server.Name}", server.Address, () => connections.Connect(server))));
        commandBox.Open("Type a command", commands, searchNote: false);
    }

    private void FindInFiles()
    {
        // What is selected on one line is most likely what to look for.
        string? selected = Active?.Selection is { } text && !text.Contains('\n') ? text : null;
        search.Start(selected);
    }

    /// <summary>Brings a view into the side panel, leaving it there if it already is.</summary>
    private void ShowView(Button strip)
    {
        if (sideButton != strip || !SidePanel.IsVisible)
        {
            OnStrip(strip, new RoutedEventArgs());
        }
    }
}

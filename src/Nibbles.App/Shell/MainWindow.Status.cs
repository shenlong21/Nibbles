using Avalonia.Controls;
using Nibbles.App.Preferences;
using Nibbles.App.ServerFiles;
using Nibbles.App.SourceControl;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Editor;

using Nibbles.App.Docking;

namespace Nibbles.App.Shell;

/// <summary>The status bar's items, each declared once in the order they stand, and the welcome screen's choices.</summary>
internal sealed partial class MainWindow
{
    private StatusItem branchStatus = null!;
    private StatusItem changesStatus = null!;
    private StatusItem problemsStatus = null!;
    private StatusItem serverStatus = null!;
    private StatusItem jobStatus = null!;
    private StatusItem gitStatus = null!;
    private StatusItem modeStatus = null!;
    private StatusItem caretStatus = null!;
    private StatusItem eolStatus = null!;
    private StatusItem encodingStatus = null!;
    private StatusItem indentStatus = null!;
    private StatusItem languageStatus = null!;

    /// <summary>The status bar's items: the branch (gone first when the bar is narrow) and the changes, set apart, the
    /// file's problems, set apart, then the rest of the file's.</summary>
    private void StartStatusBar()
    {
        StartUpdateStatus();
        branchStatus = StatusBar.Add("Switch or create a branch", icon: IconKeys.Branch, click: () => scm.ShowBranches(), apart: true, goesWhole: true);
        changesStatus = StatusBar.Add("Show the changes", Shortcuts.Git, () => tools.Show(ToolWindowIds.Git), apart: true);
        problemsStatus = StatusBar.Add("Show the file's problems", Shortcuts.Problems, () => problems.ShowCurrent(), apart: true, name: "ProblemsStatus");
        // The transfer that is running, whichever tab is in front; a click stops it. It is there only while one runs.
        jobStatus = StatusBar.Add(ServerFilesWords.StopTransferTip, click: server.StopTransfer, name: "serverJob");
        // The same for a fetch, pull, push or commit, which may have been begun with no panel open.
        gitStatus = StatusBar.Add(GitWords.StopTip, click: () => scm.Stop(), name: "gitJob");
        // The server of the page or the file in front; a click logs in again where the session is gone.
        serverStatus = StatusBar.Add(ServerFilesWords.Reconnect, click: server.ReconnectFront, apart: true, name: "ServerStatus");
        modeStatus = StatusBar.Add("Editor mode: click to leave column selection and overwrite", click: () => modes.Leave());
        caretStatus = StatusBar.Add("Go to line", Shortcuts.GoToLine, ShowGoToLine);
        eolStatus = StatusBar.Add("Line endings: click to change", click: ChooseLineEnding);
        encodingStatus = StatusBar.Add("Encoding: click to change", click: ChooseEncoding);
        indentStatus = StatusBar.Add("Indentation: click to change", click: ChooseIndentation, name: "IndentStatus");
        languageStatus = StatusBar.Add("Language");
    }

    private void StartStatus() => Empty.Chosen += OnWelcome;

    private void OnWelcome(string choice)
    {
        switch (choice)
        {
            case "folder":
                OnOpenFolder(this, new Avalonia.Interactivity.RoutedEventArgs());
                break;
            case "file":
                GoToFile();
                break;
            case "commands":
                ShowCommands();
                break;
            case "terminal":
                tools.Toggle(ToolWindowIds.Terminal);
                break;
            case "connection":
                connections.Edit(null);
                break;
            default:
                if (choice.StartsWith("recent:", StringComparison.Ordinal))
                {
                    ChooseWindow(choice["recent:".Length..]);
                }
                break;
        }
    }

    /// <summary>The folders lately open that are still there, the one open now left out. They are asked for side by side and
    /// waited for briefly, so one on a drive that does not answer does not hold the window.</summary>
    private IEnumerable<string> RecentFolders()
    {
        List<string> others = [.. Session.Recent.Where(folder => !Paths.Same(
            Path.TrimEndingDirectorySeparator(folder), Folder is { } own ? Path.TrimEndingDirectorySeparator(own) : null))];
        // Waiting here is safe: the question never comes back to this thread.
        PathFound[] found = Task.WhenAll(others.Select(folder => PathLook.Shared.AskAsync(folder, PathLook.Listed))).GetAwaiter().GetResult();
        return others.Where((_, i) => found[i] == PathFound.Folder);
    }

    private void ShowWelcome() => Empty.Show([.. RecentFolders().Take(6)]);

    private void ChooseLineEnding()
    {
        if (Active is not { } tab)
        {
            return;
        }
        string now = Workspace.LineEndings(tab.Sample);
        MenuFlyout menu = new() { Placement = PlacementMode.TopEdgeAlignedRight };
        foreach ((string name, string text) in new[] { ("LF", "\n"), ("CRLF", "\r\n") })
        {
            menu.Items.Add(MenuChoice.Of(name, name == now, () =>
            {
                tab.ConvertLineEndings(text);
                ShowDocument();
            }));
        }
        menu.ShowAt(eolStatus);
    }

    private void ChooseIndentation()
    {
        if (Active is not { } tab)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.TopEdgeAlignedRight };
        menu.Items.Add(MenuChoice.Of("As the file is", tab.IndentOverride is null, () =>
        {
            tab.IndentOverride = null;
            ShowDocument();
        }));
        foreach ((string name, bool tabs, int size) in new[] { ("Tabs", true, 4), ("2 spaces", false, 2), ("4 spaces", false, 4), ("8 spaces", false, 8) })
        {
            menu.Items.Add(MenuChoice.Of(name, tab.IndentOverride == (tabs, size), () =>
            {
                tab.IndentOverride = (tabs, size);
                ShowDocument();
            }));
        }
        menu.Items.Add(new Separator());
        // Spaces to tabs counts a tab as the width the file is read with.
        int width = tab.Editor.Indent.Size;
        foreach ((string name, bool tabs) in new[] { ("Convert Indentation to Spaces", false), ("Convert Indentation to Tabs", true) })
        {
            menu.Items.Add(ListMenus.Item(name, () =>
            {
                tab.ConvertIndentation(tabs, width);
                ShowDocument();
            }, enabled: !tab.Editor.IsReadOnly));
        }
        menu.Items.Add(new Separator());
        menu.Items.Add(ListMenus.Item(SettingsWords.Links.Indentation, () => ShowSettings(Pages.Saving)));
        menu.ShowAt(indentStatus);
    }

    private void ChooseEncoding()
    {
        if (Active is not { } tab)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.TopEdgeAlignedRight };
        menu.Items.Add(ListMenus.Sub("Reopen as", Encodings(tab, tab.IsRemote ? encoding => server.Reopen(tab, encoding) : tab.ReopenAs)));
        menu.Items.Add(ListMenus.Sub("Save as", Encodings(tab, tab.SaveAs)));
        menu.ShowAt(encodingStatus);
    }

    private IEnumerable<Control?> Encodings(EditorTab tab, Action<System.Text.Encoding> use) => TextFile.Encodings.Select(encoding =>
        ListMenus.Item(TextFile.NameOf(encoding), () =>
        {
            use(encoding);
            ShowDocument();
            ShowProblem();
        }));
}

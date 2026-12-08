using Avalonia.Controls;
using Nibbles.Core.Files;

using Nibbles.App.Docking;

namespace Nibbles.App.Shell;

/// <summary>The status bar's items, each declared once in the order they stand, and the welcome screen's choices.</summary>
internal sealed partial class MainWindow
{
    private StatusItem branchStatus = null!;
    private StatusItem changesStatus = null!;
    private StatusItem problemsStatus = null!;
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
        branchStatus = StatusBar.Add("Switch or create a branch", icon: IconKeys.Branch, click: () => scm.ShowBranches(), apart: true, goesWhole: true);
        changesStatus = StatusBar.Add("Show the changes", Shortcuts.Git, () => tools.Show(ToolWindowIds.Git), apart: true);
        problemsStatus = StatusBar.Add("Show the file's problems", Shortcuts.Problems, () => problems.ShowCurrent(), IconKeys.Problems, apart: true);
        modeStatus = StatusBar.Add("Editor mode: click to leave column selection and overwrite", click: () => modes.Leave());
        caretStatus = StatusBar.Add("Go to line", Shortcuts.GoToLine, GoToLine);
        eolStatus = StatusBar.Add("Line endings: click to change", click: ChooseLineEnding);
        encodingStatus = StatusBar.Add("Encoding the file is saved in");
        indentStatus = StatusBar.Add("Indentation: click to change", click: ChooseIndentation);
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
                    OpenFolderAt(choice["recent:".Length..]);
                }
                break;
        }
    }

    /// <summary>The folders lately open that are still there, the one open now left out.</summary>
    private IEnumerable<string> RecentFolders() => session.Recent.Where(folder => Directory.Exists(folder) && !Paths.Same(
        Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(Folder)));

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
        foreach ((string name, bool tabs, int size) in new[] { ("Tabs", true, 4), ("2 spaces", false, 2), ("4 spaces", false, 4), ("8 spaces", false, 8) })
        {
            menu.Items.Add(MenuChoice.Of(name, name == indentStatus.Text, () =>
            {
                tab.IndentOverride = (tabs, size);
                ShowDocument();
            }));
        }
        menu.ShowAt(indentStatus);
    }
}

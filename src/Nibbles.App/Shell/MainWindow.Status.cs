using Avalonia.Controls;
using Nibbles.Core.Files;

using Nibbles.App.Docking;

namespace Nibbles.App.Shell;

/// <summary>The status bar's items that can be changed, and the welcome screen's choices.</summary>
internal sealed partial class MainWindow
{
    private void StartStatus()
    {
        CaretStatus.Click += (_, _) => GoToLine();
        ChangesStatus.Click += (_, _) => tools.Show(ToolWindowIds.Git);
        EolStatus.Click += (_, _) => ChooseLineEnding();
        IndentStatus.Click += (_, _) => ChooseIndentation();
        Empty.Chosen += OnWelcome;
    }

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
                terminal.Toggle();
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

    private void ShowWelcome() =>
        Empty.Show([.. session.Recent.Where(folder => Directory.Exists(folder)
            && !string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(Folder), StringComparison.OrdinalIgnoreCase)).Take(6)]);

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
        menu.ShowAt(EolStatus);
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
            menu.Items.Add(MenuChoice.Of(name, name == IndentStatus.Text, () =>
            {
                tab.IndentOverride = (tabs, size);
                ShowDocument();
            }));
        }
        menu.ShowAt(IndentStatus);
    }
}

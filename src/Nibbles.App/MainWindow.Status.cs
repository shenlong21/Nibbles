using Avalonia.Controls;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>The status bar's items that can be changed, and the welcome screen's choices.</summary>
internal sealed partial class MainWindow
{
    private void StartStatus()
    {
        CaretStatus.Click += (_, _) => GoToLine();
        ChangesStatus.Click += (_, _) => ShowView(GitStrip);
        BranchStatusPanel.Click += (_, _) => BranchButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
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
                OnToggleTerminal(this, new Avalonia.Interactivity.RoutedEventArgs());
                break;
            case "connection":
                EditConnection(null);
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
            && !string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(root.Path), StringComparison.OrdinalIgnoreCase)).Take(6)]);

    private void ChooseLineEnding()
    {
        if (Active is not { } tab)
        {
            return;
        }
        string now = Workspace.LineEndings(tab.Editor.Text);
        MenuFlyout menu = new() { Placement = PlacementMode.TopEdgeAlignedRight };
        foreach ((string name, string text) in new[] { ("LF", "\n"), ("CRLF", "\r\n") })
        {
            MenuItem item = new() { Header = new TextBlock { Text = name == now ? $"✓ {name}" : name } };
            item.Click += (_, _) =>
            {
                tab.ConvertLineEndings(text);
                ShowDocument();
            };
            menu.Items.Add(item);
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
            MenuItem item = new() { Header = new TextBlock { Text = name } };
            item.Click += (_, _) =>
            {
                tab.IndentOverride = (tabs, size);
                ShowDocument();
            };
            menu.Items.Add(item);
        }
        menu.ShowAt(IndentStatus);
    }
}

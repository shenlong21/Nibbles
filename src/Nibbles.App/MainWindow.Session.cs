using Avalonia.Controls;
using Avalonia.Interactivity;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>Bringing back what was open, and the Markdown preview's switch.</summary>
internal sealed partial class MainWindow
{
    public static readonly string SessionFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nibbles", "session.json");

    private Session session = new();
    private bool restoring;

    /// <summary>Takes up the window's layout and the folder's tabs as they were left.</summary>
    public void Restore(Session from)
    {
        session = from;
        WindowLayout layout = from.Layout;
        Width = Math.Clamp(layout.Width, MinWidth, Sizes.WindowMost);
        Height = Math.Clamp(layout.Height, MinHeight, Sizes.WindowMost);
        if (layout.Maximized)
        {
            WindowState = WindowState.Maximized;
        }
        sideWidth = new GridLength(Math.Clamp(layout.SideWidth, Sizes.SideLeast, Sizes.SideMost));
        Body.ColumnDefinitions[1].Width = sideWidth;
        terminalHeight = new GridLength(Math.Clamp(layout.TerminalHeight, Sizes.PanelLeast, Sizes.PanelMost));
        if (!layout.SideShown)
        {
            ShowSidePanel(false);
        }
        RestoreTabs();
    }

    private void RestoreTabs()
    {
        if (session.For(root.Path) is not { } state)
        {
            return;
        }
        restoring = true;
        foreach (OpenTab open in state.Tabs)
        {
            if (File.Exists(open.Path))
            {
                OpenFile(open.Path);
                if (Active is { } tab && string.Equals(tab.Path, open.Path, StringComparison.OrdinalIgnoreCase))
                {
                    tab.Editor.CaretOffset = Math.Clamp(open.Caret, 0, tab.Editor.Document.TextLength);
                    tab.Previewing = open.Preview && tab.IsMarkdown;
                    tab.ScrollToCaretWhenShown();
                }
            }
        }
        restoring = false;
        if (tabs.OfType<EditorTab>().FirstOrDefault(tab => tab.Path == state.Active) is { } active)
        {
            Tabs.SelectedItem = active;
        }
        ShowActive();
    }

    private void RememberSession()
    {
        // Until the window is up its size reads as nothing, and the session read at the start is not yet taken up.
        if (restoring || !IsLoaded)
        {
            return;
        }
        List<OpenTab> open = [.. tabs.OfType<EditorTab>().Select(tab => new OpenTab(tab.Path, tab.Editor.CaretOffset, tab.Previewing))];
        session.Remember(root.Path, new FolderState(open, Active?.Path));
        bool normal = WindowState == WindowState.Normal;
        session.Layout = new WindowLayout(
            // A maximized window keeps the size it goes back to.
            normal ? Bounds.Width : session.Layout.Width,
            normal ? Bounds.Height : session.Layout.Height,
            WindowState == WindowState.Maximized,
            SidePanel.IsVisible ? Body.ColumnDefinitions[1].Width.Value : sideWidth.Value,
            SidePanel.IsVisible,
            Terminals.IsVisible ? Work.RowDefinitions[2].Height.Value : terminalHeight.Value);
        try
        {
            session.Save(SessionFile);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // Another window may be writing it; the next time will do.
        }
    }

    private void TogglePreview()
    {
        if (Active is not { IsMarkdown: true } tab)
        {
            return;
        }
        tab.Previewing = !tab.Previewing;
        ShowPreviewButton();
        tab.Focus();
    }

    private void ShowPreviewButton()
    {
        PreviewButton.IsVisible = Active?.IsMarkdown == true;
        PreviewButton.Content = Active?.Previewing == true ? "Source" : "Preview";
    }

    private void OnTogglePreview(object? sender, RoutedEventArgs e) => TogglePreview();
}

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Nibbles.App;

/// <summary>What shows where the editor is while nothing is open: who this is, how to begin, and where you were.</summary>
internal sealed class Welcome : ScrollViewer
{
    private readonly StackPanel recent = new() { Spacing = 2 };
    private readonly TextBlock recentTitle = new() { Text = "Recent", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 26, 0, 6) };

    public Welcome()
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        this[!BackgroundProperty] = this.GetResourceObservable("EditorBrush").ToBinding();

        Image logo = new()
        {
            Source = new Bitmap(AssetLoader.Open(new Uri("avares://nibbles/Assets/Icon.png"))),
            Width = 72,
            Height = 72,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        TextBlock name = new() { Text = "Nibbles", FontSize = 28, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 14, 0, 0) };
        TextBlock about = new() { Text = $"A lightweight IDE for scripts and text files  ·  {SettingsWindow.Version}" };
        about.Classes.Add("muted");
        about[!TextBlock.ForegroundProperty] = about.GetResourceObservable("MutedBrush").ToBinding();

        StackPanel actions = new() { Spacing = 2, Margin = new Thickness(0, 26, 0, 0) };
        actions.Children.Add(Row("Open Folder", "Ctrl+K", "folder"));
        actions.Children.Add(Row("Go to File", "Ctrl+P", "file"));
        actions.Children.Add(Row("Command Palette", "Ctrl+Shift+P", "commands"));
        actions.Children.Add(Row("Open Terminal", "Ctrl+`", "terminal"));
        actions.Children.Add(Row("New Connection", string.Empty, "connection"));

        Content = new Border
        {
            Padding = new Thickness(40),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel { Width = 420, Children = { logo, name, about, actions, recentTitle, recent } },
        };
    }

    /// <summary>Raised with what was chosen: an action's name, or "recent:" and a folder's path.</summary>
    public event Action<string>? Chosen;

    public void Show(IReadOnlyList<string> folders)
    {
        recent.Children.Clear();
        recentTitle.IsVisible = folders.Count > 0;
        foreach (string folder in folders)
        {
            Button row = new() { Classes = { "flat" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(8, 6) };
            TextBlock where = new() { Text = folder, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
            where[!TextBlock.ForegroundProperty] = where.GetResourceObservable("MutedBrush").ToBinding();
            row.Content = new StackPanel
            {
                Children = { new TextBlock { Text = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)), FontWeight = FontWeight.Medium }, where },
            };
            ToolTip.SetTip(row, folder);
            row.Click += (_, _) => Chosen?.Invoke("recent:" + folder);
            recent.Children.Add(row);
        }
    }

    private Button Row(string title, string keys, string id)
    {
        DockPanel row = new();
        if (keys.Length > 0)
        {
            Border chip = new()
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 1),
                BorderThickness = new Thickness(1),
                Child = new TextBlock { Text = keys, FontSize = 11 },
            };
            chip[!Border.BorderBrushProperty] = chip.GetResourceObservable("PopupBorderBrush").ToBinding();
            ((TextBlock)chip.Child)[!TextBlock.ForegroundProperty] = chip.GetResourceObservable("MutedBrush").ToBinding();
            DockPanel.SetDock(chip, Dock.Right);
            row.Children.Add(chip);
        }
        row.Children.Add(new TextBlock { Text = title, VerticalAlignment = VerticalAlignment.Center });
        Button button = new()
        {
            Classes = { "flat" },
            Content = row,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Padding = new Thickness(8, 7),
        };
        button.Click += (_, _) => Chosen?.Invoke(id);
        return button;
    }
}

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
    private readonly StackPanel recent = new() { Spacing = Gaps.Hair };
    private readonly TextBlock recentTitle = new() { Text = "Recent", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, Gaps.Page, 0, Gaps.Small) };

    public Welcome()
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        this[!BackgroundProperty] = this.GetResourceObservable("EditorBrush").ToBinding();

        Image logo = new()
        {
            Source = new Bitmap(AssetLoader.Open(new Uri("avares://nibbles/Assets/Icon.png"))),
            Width = Sizes.Logo,
            Height = Sizes.Logo,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        TextBlock name = new() { Text = "Nibbles", FontSize = TextSizes.Display, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, Gaps.Group, 0, 0) };
        TextBlock about = new() { Text = $"A lightweight IDE for scripts and text files  ·  {SettingsWindow.Version}" };
        about.Classes.Add("muted");
        about[!TextBlock.ForegroundProperty] = about.GetResourceObservable("MutedBrush").ToBinding();

        StackPanel actions = new() { Spacing = Gaps.Hair, Margin = new Thickness(0, Gaps.Page, 0, 0) };
        actions.Children.Add(Row("Open Folder", Shortcuts.OpenFolder, "folder"));
        actions.Children.Add(Row("Go to File", Shortcuts.GoToFile, "file"));
        actions.Children.Add(Row("Command Palette", Shortcuts.Commands, "commands"));
        actions.Children.Add(Row("Open Terminal", Shortcuts.Terminal, "terminal"));
        actions.Children.Add(Row("New Connection", string.Empty, "connection"));

        Content = new Border
        {
            Padding = Insets.Screen,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel { Width = PopupFrame.Narrow, Children = { logo, name, about, actions, recentTitle, recent } },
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
            Button row = new() { Classes = { "flat" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = Insets.Field };
            TextBlock where = new() { Text = folder, FontSize = TextSizes.Small, TextTrimming = TextTrimming.CharacterEllipsis };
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
                CornerRadius = Radii.Small,
                Padding = Insets.Chip,
                BorderThickness = Hairlines.Round,
                Child = new TextBlock { Text = keys, FontSize = TextSizes.Small },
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
            Padding = Insets.Field,
        };
        button.Click += (_, _) => Chosen?.Invoke(id);
        return button;
    }
}

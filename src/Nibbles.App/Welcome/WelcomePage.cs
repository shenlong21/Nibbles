using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Nibbles.App.Welcome;

/// <summary>What shows where the editor is while nothing is open, as Passenger's start page does: the mark and the name, the
/// actions as tiles, then where you were.</summary>
internal sealed class WelcomePage : ScrollViewer
{
    private readonly StackPanel recent = new() { Spacing = Gaps.Hair };
    private readonly TextBlock recentTitle = new() { Text = "Recent", Classes = { StyleClasses.WelcomeSection }, Margin = new Thickness(0, 0, 0, Gaps.Wide) };

    public WelcomePage()
    {
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Editor).ToBinding();

        Image mark = new() { Source = new Bitmap(AssetLoader.Open(new Uri("avares://nibbles/Assets/Icon.png"))), Classes = { StyleClasses.WelcomeMark } };
        TextBlock name = new() { Text = "Nibbles", Classes = { StyleClasses.WelcomeTitle } };
        TextBlock about = new() { Text = $"A lightweight IDE for scripts and text files. Version {Product.Version}.", TextWrapping = TextWrapping.Wrap };
        about[!TextBlock.ForegroundProperty] = about.GetResourceObservable(BrushKeys.Muted).ToBinding();
        Grid hero = new() { Classes = { StyleClasses.WelcomeHero }, ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        hero.Children.Add(mark);
        hero.Children.Add(new StackPanel { [Grid.ColumnProperty] = 1, VerticalAlignment = VerticalAlignment.Center, Children = { name, about } });

        WrapPanel actions = new() { Classes = { StyleClasses.WelcomeActions } };
        actions.Children.Add(Action(IconKeys.FolderOpen, "Open Folder", Shortcuts.OpenFolder, "folder"));
        actions.Children.Add(Action(IconKeys.Search, "Go to File", Shortcuts.GoToFile, "file"));
        actions.Children.Add(Action(IconKeys.Menu, "Command Palette", Shortcuts.Commands, "commands"));
        actions.Children.Add(Action(IconKeys.Terminal, "Open Terminal", Shortcuts.Terminal, "terminal"));
        actions.Children.Add(Action(IconKeys.Server, "New Connection", "A saved SSH login", "connection"));
        // As many across as fit whole, in rows as even as they go, so no tile is cut off at its edge or left alone in a row.
        actions.SizeChanged += (_, e) =>
        {
            double gap = actions.ItemSpacing;
            int fit = Math.Clamp((int)((e.NewSize.Width + gap) / (Sizes.TileLeast + gap)), 1, actions.Children.Count);
            int rows = (actions.Children.Count + fit - 1) / fit;
            int across = (actions.Children.Count + rows - 1) / rows;
            actions.ItemWidth = Math.Floor((e.NewSize.Width - (across - 1) * gap) / across);
        };

        Content = new StackPanel
        {
            Classes = { StyleClasses.WelcomePage },
            Children = { hero, actions, recentTitle, recent },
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
            string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));
            Border badge = new() { Classes = { StyleClasses.Initials } };
            badge[!Border.BackgroundProperty] = badge.GetResourceObservable(BrushKeys.Badge).ToBinding();
            TextBlock letters = new() { Text = ProjectNames.Initials(name), FontSize = TextSizes.Small, FontWeight = FontWeight.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            letters[!TextBlock.ForegroundProperty] = letters.GetResourceObservable(BrushKeys.BadgeText).ToBinding();
            badge.Child = letters;
            TextBlock where = new() { Text = folder, FontSize = TextSizes.Caption, TextTrimming = TextTrimming.CharacterEllipsis };
            where[!TextBlock.ForegroundProperty] = where.GetResourceObservable(BrushKeys.Muted).ToBinding();
            DockPanel.SetDock(badge, Dock.Left);
            DockPanel line = new()
            {
                Height = Sizes.RecentRow,
                Children =
                {
                    badge,
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        Children = { new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }, where },
                    },
                },
            };
            Button row = new() { Classes = { StyleClasses.Flat, StyleClasses.RecentRow }, Content = line };
            ToolTip.SetTip(row, folder);
            row.Click += (_, _) => Chosen?.Invoke("recent:" + folder);
            recent.Children.Add(row);
        }
    }

    /// <summary>An action's tile: its icon on a chip, its words at its left.</summary>
    private Button Action(string icon, string title, string hint, string id)
    {
        PathIcon glyph = new() { Data = FileLook.Icon(icon), Classes = { StyleClasses.WelcomeActionIcon } };
        Border chip = new() { Classes = { StyleClasses.WelcomeActionChip }, Child = glyph, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(chip, Dock.Left);
        TextBlock label = new() { Text = title, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
        TextBlock what = new() { Text = hint, Classes = { StyleClasses.WelcomeActionHint }, TextTrimming = TextTrimming.CharacterEllipsis };
        Button button = new()
        {
            Classes = { StyleClasses.WelcomeAction },
            Content = new DockPanel { Children = { chip, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { label, what } } } },
        };
        button.Click += (_, _) => Chosen?.Invoke(id);
        return button;
    }
}

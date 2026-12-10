using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Nibbles.Ui;

/// <summary>The header of every tool window, a side one's and a bottom one's alike (docs/side-panels.md): its title, any parts
/// after it, the window's own buttons, then ⋮ Options and Hide, in that order, in a <see cref="ToolbarRow"/> so that what
/// follows the title gives way before the buttons do. A <see cref="ChosenMark"/> lies along its top and shows while the window
/// that holds the header has the keys (the <c>toolWindow</c> class, Styles.axaml). The header only says what was asked; the dock
/// answers: Hide, the Options menu and a window's maximizing.</summary>
public sealed class ToolHeader : Panel
{
    /// <summary>The words of the header's two fixed buttons, which the Options menu's items take as well.</summary>
    public const string OptionsWord = "Options";

    public const string HideWord = "Hide";

    private readonly TextBlock title = new()
    {
        Classes = { StyleClasses.PaneTitle },
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis,
        [ShrinkingRow.LeastProperty] = Sizes.TitleLeast,
        [ShrinkingRow.GivesWayLastProperty] = true,
    };

    private readonly ShrinkingRow end = new()
    {
        Spacing = Gaps.Small,
        Margin = Insets.PanelActions,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private readonly ShrinkingRow beside;
    private readonly Button options;
    private readonly List<Control> own = [];

    /// <param name="keys">The keys that show or hide the window, named in Hide's tip.</param>
    public ToolHeader(string? keys = null)
    {
        Classes.Add(StyleClasses.ToolHeader);
        // So that a double click on its empty room is heard here.
        Background = Brushes.Transparent;
        // A bottom window's bar in a side too narrow for it is cut short at its buttons, which it does not draw over.
        beside = new ShrinkingRow { VerticalAlignment = VerticalAlignment.Center, Spacing = Gaps.Normal, ClipToBounds = true, Children = { title } };
        options = ToolButtons.Glyph(IconKeys.More, OptionsWord);
        options.Click += (_, _) => OptionsRequested?.Invoke(options);
        options.IsVisible = false;
        end.Children.Add(options);
        end.Children.Add(ToolButtons.Glyph(IconKeys.Minimize, HideWord, Hide, keys));
        DockPanel.SetDock(end, Dock.Right);
        ToolbarRow row = new() { Children = { end, beside } };
        row.Bind(HeightProperty, row.GetResourceObservable(ResourceKeys.HeaderHeight));
        title.Bind(MarginProperty, title.GetResourceObservable(ResourceKeys.ToolTitle));
        Children.Add(row);
        Children.Add(new ChosenMark { Side = Avalonia.Controls.Dock.Top });
        DoubleTapped += (_, e) =>
        {
            if (e.Source is not Visual source || source.FindAncestorOfType<Button>(includeSelf: true) is null)
            {
                MaximizeRequested?.Invoke();
            }
        };
    }

    /// <summary>The window's title.</summary>
    public string? Title
    {
        get => title.Text;
        set => title.Text = value;
    }

    /// <summary>Puts a part after the title: a bottom window's filters, counts and fields. These give way before the title,
    /// the last first, and one that has no room goes whole rather than being cut (a window moved to a narrow side).</summary>
    public void AddPart(Control part)
    {
        ShrinkingRow.SetKeepsWidth(title, true);
        ShrinkingRow.SetGoesWhole(part, true);
        beside.Children.Add(part);
    }

    /// <summary>The Options button, which shows once the dock has a menu for it (<see cref="OptionsRequested"/> is answered).</summary>
    public bool ShowsOptions
    {
        get => options.IsVisible;
        set => options.IsVisible = value;
    }

    /// <summary>Hide was pressed, or <see cref="Hide"/> called.</summary>
    public event Action? HideRequested;

    /// <summary>Options was pressed: the menu opens from the button given.</summary>
    public event Action<Control>? OptionsRequested;

    /// <summary>A double click on the header, not on one of its buttons.</summary>
    public event Action? MaximizeRequested;

    /// <summary>Asks for the window to be hidden, as the Hide button does.</summary>
    public void Hide() => HideRequested?.Invoke();

    /// <summary>Puts the window's own buttons before Options, in place of those it had.</summary>
    public void SetButtons(IEnumerable<Control> buttons)
    {
        // A button may have been taken by another header since (its window moved): only what this one still holds is removed.
        foreach (Control button in own)
        {
            end.Children.Remove(button);
        }
        own.Clear();
        foreach (Control button in buttons)
        {
            if (button.Parent is Panel held)
            {
                held.Children.Remove(button);
            }
            end.Children.Insert(own.Count, button);
            own.Add(button);
        }
    }
}

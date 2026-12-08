using Avalonia.Controls;
using Avalonia.Layout;

namespace Nibbles.Ui;

/// <summary>The window's own buttons at the end of a title bar (the main window's, a dialog's): minimise, maximise and
/// close, or close alone, each acting on the window it stands in.</summary>
public sealed class CaptionButtons : StackPanel
{
    private readonly Button minimize;
    private readonly Button maximize;

    public CaptionButtons()
    {
        Orientation = Orientation.Horizontal;
        minimize = Made(IconKeys.CaptionMinimize, "Minimize", window => window.WindowState = WindowState.Minimized);
        maximize = Made(IconKeys.CaptionMaximize, "Maximize",
            window => window.WindowState = window.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
        Button close = Made(IconKeys.Close, "Close", window => window.Close());
        close.Classes.Add(StyleClasses.Close);
        Children.AddRange([minimize, maximize, close]);
    }

    protected override Type StyleKeyOverride => typeof(StackPanel);

    /// <summary>Whether there is only Close, as a dialog has.</summary>
    public bool CloseOnly
    {
        get => !minimize.IsVisible;
        set => minimize.IsVisible = maximize.IsVisible = !value;
    }

    private Button Made(string icon, string tip, Action<Window> run)
    {
        Button button = new()
        {
            Classes = { StyleClasses.Flat, StyleClasses.Caption },
            Width = Sizes.CaptionButton,
            CornerRadius = Radii.None,
            Content = new PathIcon { Data = Icons.Get(icon) },
        };
        Tips.Set(button, tip);
        button.Click += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is Window window)
            {
                run(window);
            }
        };
        return button;
    }
}

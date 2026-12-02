using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;

namespace Nibbles.App;

/// <summary>A dialog with the app's own title strip in place of Windows': the same look as the main window's, a close
/// button that turns red, and Escape to close.</summary>
internal class DialogWindow : Window
{
    private readonly ContentControl body = new();

    public DialogWindow(string title, double width)
    {
        Title = title;
        Width = width;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ExtendClientAreaToDecorationsHint = true;
        ExtendClientAreaTitleBarHeightHint = 36;
        WindowDecorations = WindowDecorations.BorderOnly;
        this[!BackgroundProperty] = this.GetResourceObservable("PanelBrush").ToBinding();

        TextBlock name = new() { Text = title, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Gaps.Wide, 0) };
        name.Classes.Add("dialogTitle");
        Button close = new() { Classes = { "flat", "caption", "close" }, Width = Sizes.CaptionButton, CornerRadius = Radii.None };
        close.Content = new PathIcon { Data = FileLook.Icon("Icon.Close") };
        ToolTip.SetTip(close, "Close");
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        DockPanel strip = new() { Height = Sizes.TitleBar, Children = { close, name } };
        strip.Classes.Add("dialogStrip");
        strip.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(strip).Properties.IsLeftButtonPressed && e.Source is not Button)
            {
                BeginMoveDrag(e);
            }
        };

        // The strip sits over the window's top, and the content is laid out below it.
        base.Content = new DockPanel
        {
            Children =
            {
                Docked(strip, Dock.Top),
                new Border { Child = body },
            },
        };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && !e.Handled)
            {
                Close();
            }
        };
    }

    /// <summary>What the dialog shows under its title.</summary>
    public new object? Content
    {
        get => body.Content;
        set => body.Content = value;
    }

    private static T Docked<T>(T control, Dock dock) where T : Control
    {
        DockPanel.SetDock(control, dock);
        return control;
    }
}

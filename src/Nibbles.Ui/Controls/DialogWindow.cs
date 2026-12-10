using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>A dialog with the app's own title strip in place of Windows': the same look as the main window's, a close
/// button that turns red, and Escape to close.</summary>
public class DialogWindow : Window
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
        ExtendClientAreaTitleBarHeightHint = Sizes.TitleBar;
        WindowDecorations = WindowDecorations.BorderOnly;
        this[!BackgroundProperty] = this.GetResourceObservable(BrushKeys.Panel).ToBinding();

        TextBlock name = new() { Text = title, Classes = { StyleClasses.Strong }, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Gaps.Wide, 0) };
        CaptionButtons close = new() { CloseOnly = true };
        DockPanel.SetDock(close, Dock.Right);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        ToolbarRow strip = new() { Height = Sizes.TitleBar, Children = { close, new ShrinkingRow { Children = { name } } } };
        strip.Classes.Add(StyleClasses.DialogStrip);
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

    /// <summary>A dialog of a fixed size that may be resized, down to the window's least size (or its own width where that
    /// is less): Settings.</summary>
    public DialogWindow(string title, double width, double height) : this(title, width)
    {
        SizeToContent = SizeToContent.Manual;
        Height = height;
        CanResize = true;
        MinWidth = Math.Min(Sizes.WindowLeastWidth, width);
        MinHeight = Math.Min(Sizes.WindowLeastHeight, height);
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

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core;

namespace Nibbles.App;

/// <summary>A terminal shown as one of the editor's tabs.</summary>
internal sealed class TerminalTab : ITab
{
    private readonly Panel host = new();
    private readonly Button copy = new()
    {
        Classes = { "flat" },
        FontSize = TextSizes.Caption,
        Margin = new Thickness(0, Gaps.Normal, Gaps.Page, 0),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
    };

    public TerminalTab(TerminalHandle handle)
    {
        Handle = handle;
        handle.View.IsVisible = true;
        host.Children.Add(handle.View);
        if (handle.Server?.Secret is not null)
        {
            copy.Content = handle.Server.UsesKey ? "Copy passphrase" : "Copy password";
            copy.Click += (_, _) => CopyRequested?.Invoke(handle.Server);
            host.Children.Add(copy);
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { }
        remove { }
    }

    /// <summary>Raised by the Copy password button, which stays with the terminal wherever it is.</summary>
    public event Action<Connection>? CopyRequested;

    public TerminalHandle Handle { get; }

    public string Title => Handle.Title;

    public bool IsDirty => false;

    public string Path => Handle.Title;

    public Geometry Glyph => FileLook.Icon(Handle.Server is null ? "Icon.Terminal" : "Icon.Server");

    public IBrush Tint => Brushes.Gray;

    public Control View => host;

    /// <summary>Lets the terminal's view go, for its next home.</summary>
    public void Release() => host.Children.Remove(Handle.View);
}

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Remote;

namespace Nibbles.App.Terminals;

/// <summary>A terminal shown as one of the editor's tabs.</summary>
internal sealed class TerminalTab : ITab
{
    private readonly Panel host = new();
    private readonly CopyButton copy = new()
    {
        Margin = new Thickness(0, Gaps.Normal, Gaps.Page, 0),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Top,
    };

    public bool Pinned { get; set; }

    public TerminalTab(TerminalHandle handle)
    {
        Handle = handle;
        handle.Surface.IsVisible = true;
        host.Children.Add(handle.Surface);
        if (handle.Server?.HasSavedSecret == true)
        {
            copy.Label = handle.Server.UsesKey ? "Copy passphrase" : "Copy password";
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

    public Geometry Glyph => FileLook.Icon(Handle.Server is null ? IconKeys.Terminal : IconKeys.Server);

    public IBrush Tint => FileLook.Plain;

    public Control View => host;

    /// <summary>Lets the terminal's view go, for its next home.</summary>
    public void Release() => host.Children.Remove(Handle.Surface);
}

using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>Something the tab bar shows.</summary>
public interface ITab : INotifyPropertyChanged
{
    string Title { get; }

    /// <summary>Whether it holds something not yet saved.</summary>
    bool IsDirty { get; }

    /// <summary>Whether it is pinned: it stands first, and closing many tabs leaves it.</summary>
    bool Pinned { get; set; }

    /// <summary>The file it is of.</summary>
    string Path { get; }

    Geometry Glyph { get; }

    IBrush Tint { get; }

    Control View { get; }
}

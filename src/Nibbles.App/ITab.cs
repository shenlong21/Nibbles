using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media;

namespace Nibbles.App;

/// <summary>Something the tab bar shows.</summary>
internal interface ITab : INotifyPropertyChanged
{
    string Title { get; }

    /// <summary>Whether it holds something not yet saved.</summary>
    bool IsDirty { get; }

    /// <summary>The file it is of.</summary>
    string Path { get; }

    Geometry Glyph { get; }

    IBrush Tint { get; }

    Control View { get; }
}

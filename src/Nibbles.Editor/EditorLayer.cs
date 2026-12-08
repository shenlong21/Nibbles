using Avalonia;
using Avalonia.Controls;
using Passenger.Editor;

namespace Nibbles.Editor;

/// <summary>Where an editor's cards and lists lie: over it, inside the window, never in a popup window of their own, which
/// would take the pointer from the text wherever it covered it. It takes no pointer where nothing lies.</summary>
public sealed class EditorLayer : Canvas
{
    private readonly CodeEditor editor;

    public EditorLayer(CodeEditor editor)
    {
        this.editor = editor;
        ZIndex = 1;
    }

    /// <summary>Where a range of the text's first row is, in this layer's coordinates.</summary>
    public Rect Of(int start, int length)
    {
        Point from = editor.PointOf(start);
        Point to = editor.PointOf(Math.Min(start + Math.Max(1, length), editor.Document.Snapshot.Length));
        double width = to.Y == from.Y ? to.X - from.X : editor.Bounds.Width - from.X;
        return new Rect(editor.TranslatePoint(from, this) ?? from, new Size(Math.Max(1, width), editor.LineHeight));
    }

    /// <summary>Puts a card just under a range of the text, or over it where there is more room there, inside the editor and
    /// never over the range itself; too tall for that room, it is no taller than it.</summary>
    public void Place(Control card, Rect range, double widest, double tallest = double.PositiveInfinity)
    {
        Size room = Bounds.Size;
        double under = range.Bottom + Gaps.Hair;
        double roomUnder = Math.Max(0, room.Height - under);
        double roomOver = Math.Max(0, range.Y - Gaps.Hair);
        card.IsVisible = true;
        card.MaxWidth = Math.Min(widest, room.Width);
        card.MaxHeight = tallest;
        card.Measure(Size.Infinity);
        bool below = card.DesiredSize.Height <= roomUnder || roomUnder >= roomOver;
        card.MaxHeight = Math.Min(tallest, below ? roomUnder : roomOver);
        card.Measure(Size.Infinity);
        Size size = card.DesiredSize;
        SetLeft(card, Math.Clamp(range.X, 0, Math.Max(0, room.Width - size.Width)));
        SetTop(card, below ? under : range.Y - Gaps.Hair - size.Height);
    }
}

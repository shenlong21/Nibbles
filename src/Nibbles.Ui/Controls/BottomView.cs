using Avalonia.Controls;

namespace Nibbles.Ui;

/// <summary>The view of a window in the panel under the editor (docs/side-panels.md): one bar (its title, then its own parts,
/// at the end its buttons and Hide) over a hairline, then what it shows, on a tool window's ground. Every bottom window's
/// view is one: the dock refuses any other.</summary>
public class BottomView : DockPanel
{
    public BottomView()
    {
        Classes.Add(StyleClasses.ToolWindow);
        Bind(BackgroundProperty, this.GetResourceObservable(BrushKeys.Panel));
    }

    protected override Type StyleKeyOverride => typeof(DockPanel);

    /// <summary>The bar's Hide was pressed.</summary>
    public event Action? HideRequested;

    /// <summary>Asks for the window to be hidden, as the bar's Hide does.</summary>
    protected void RequestHide() => HideRequested?.Invoke();

    /// <summary>Puts the bar along the top: <paramref name="parts"/> after the title, <paramref name="end"/> before Hide,
    /// whose tip names <paramref name="keys"/>, if it has any. In a bar too narrow for all of it (half of a split panel), an
    /// end that may go whole (<see cref="ShrinkingRow.GoesWholeProperty"/>) goes, so that nothing draws over another.</summary>
    protected void AddBar(string title, Control parts, string? keys, params Control[] end)
    {
        Header = new ToolHeader(keys) { Title = title };
        Header.AddPart(parts);
        Header.SetButtons(end);
        Header.HideRequested += RequestHide;
        Border bar = new() { BorderThickness = Hairlines.Below, Child = Header, [DockProperty] = Dock.Top };
        bar.Bind(Border.BorderBrushProperty, bar.GetResourceObservable(BrushKeys.BorderLine));
        Children.Insert(0, bar);
    }

    /// <summary>The bar's header, once <see cref="AddBar"/> has made it: the dock takes its Options and its double click.</summary>
    public ToolHeader? Header { get; private set; }
}

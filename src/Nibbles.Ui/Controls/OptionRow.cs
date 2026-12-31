using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Nibbles.Ui;

/// <summary>An option's row in an options page, as Passenger's: its label, what edits it, and under the editor its note, the
/// line saying why it is greyed, what a folder's files set over it, and a link that gives it its default back. On a page with
/// room for the labels' column beside the widest editor the label stands at the left, level with the editor's first line and
/// the lines under the editor right under it; on a narrower page the label stands above the editor, and a lone tick box
/// stands before its label. Made only through <see cref="FormRows.Setting"/>.</summary>
public sealed class OptionRow : Panel
{
    /// <summary>The words of the link that gives an option its default back.</summary>
    public const string ResetWords = "Reset to default";

    /// <summary>Between the label, the editor and the lines under it.</summary>
    private const double Gap = Gaps.Tight;

    /// <summary>Between a tick box and the label after it, and between the label's column and the editor's.</summary>
    private const double BoxGap = Gaps.Normal;

    /// <summary>The labels' column beside the editors: as wide as a form's labels grow, and the gap after them.</summary>
    private const double LabelColumn = Sizes.FormLabel + Gaps.Wide;

    private readonly List<Control> under = [];

    internal OptionRow(string label, Control editor, string? note)
    {
        Label = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap };
        Editor = editor;
        Note = note is null ? null : FormRows.Note(note);
        Why = Underline(FormRows.Note());
        SaidOver = new TextBlock { Classes = { StyleClasses.Muted, StyleClasses.Caption, StyleClasses.Code }, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        Reset = Buttons.Link(ResetWords, () => ResetRequested?.Invoke());
        Reset.IsVisible = false;
        Reset.HorizontalAlignment = HorizontalAlignment.Left;
        AutomationProperties.SetLabeledBy(editor, Label);
        Children.Add(Label);
        Children.Add(editor);
        foreach (Control line in new Control?[] { Note, Why, SaidOver, Reset }.OfType<Control>())
        {
            under.Add(line);
            Children.Add(line);
        }
    }

    public TextBlock Label { get; }

    public Control Editor { get; }

    public TextBlock? Note { get; }

    /// <summary>The line that says why the option is greyed; shown only while it is.</summary>
    public TextBlock Why { get; }

    /// <summary>What the open folder's files set over the option, a line each; shown only while it says something.</summary>
    public TextBlock SaidOver { get; }

    /// <summary>The link that puts the default back; shown only on an option changed from it.</summary>
    public Button Reset { get; }

    /// <summary>Raised when the Reset link is used.</summary>
    public event Action? ResetRequested;

    /// <summary>Whether the label stands above the editor (or after its tick box), as laid out last.</summary>
    public bool IsStacked { get; private set; }

    /// <summary>Whether the option is greyed, and so says why.</summary>
    public bool IsOff => !Editor.IsEnabled;

    /// <summary>Greys the option and says why, or, given none, takes the grey off.</summary>
    public void TurnOff(string? why)
    {
        Editor.IsEnabled = why is null;
        Why.Text = why;
        Why.IsVisible = why is not null;
    }

    /// <summary>Says what a folder's files set over the option, one line each; none hides the lines.</summary>
    public void SayOver(IReadOnlyList<string> lines)
    {
        SaidOver.Text = string.Join('\n', lines);
        SaidOver.IsVisible = lines.Count > 0;
    }

    /// <summary>Shows the Reset link while the option is not at its default.</summary>
    public void ShowReset(bool changed) => Reset.IsVisible = changed;

    /// <summary>Whether a page of this width stands its rows' labels above their editors.</summary>
    public static bool Stacks(double width) => width < LabelColumn + Sizes.OptionEditor;

    /// <summary>Whether the editor is a tick box with no words of its own, which stands before its label on a narrow page.</summary>
    private bool Boxed => Editor is CheckBox { Content: null };

    private static TextBlock Underline(TextBlock line)
    {
        line.IsVisible = false;
        return line;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = availableSize.Width;
        IsStacked = Stacks(width);
        if (!IsStacked)
        {
            Editor.Measure(new Size(width - LabelColumn, double.PositiveInfinity));
            IsStacked = Editor.DesiredSize.Width > width - LabelColumn;
        }
        if (!IsStacked)
        {
            Label.Measure(new Size(Sizes.FormLabel, double.PositiveInfinity));
            MeasureUnder(width - LabelColumn);
            (double label, double editor) = Tops();
            return new Size(LabelColumn + Math.Max(Editor.DesiredSize.Width, UnderWidth()),
                Math.Max(label + Label.DesiredSize.Height, editor + Editor.DesiredSize.Height + Below()));
        }
        Editor.Measure(new Size(width, double.PositiveInfinity));
        if (Boxed)
        {
            double lead = Editor.DesiredSize.Width + BoxGap;
            Label.Measure(new Size(Math.Max(0, width - lead), double.PositiveInfinity));
            MeasureUnder(width, lead);
            (double label, double editor) = Tops();
            return new Size(lead + Math.Max(Label.DesiredSize.Width, UnderWidth()),
                Math.Max(label + Label.DesiredSize.Height + Below(), editor + Editor.DesiredSize.Height));
        }
        Label.Measure(new Size(width, double.PositiveInfinity));
        MeasureUnder(width);
        return new Size(Math.Max(Label.DesiredSize.Width, Math.Max(Editor.DesiredSize.Width, UnderWidth())),
            Label.DesiredSize.Height + Gap + Editor.DesiredSize.Height + Below());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double width = finalSize.Width;
        if (IsStacked && Boxed)
        {
            double lead = Editor.DesiredSize.Width + BoxGap;
            (double label, double editor) = Tops();
            Editor.Arrange(new Rect(0, editor, Editor.DesiredSize.Width, Editor.DesiredSize.Height));
            Label.Arrange(new Rect(lead, label, Math.Max(0, width - lead), Label.DesiredSize.Height));
            ArrangeUnder(lead, label + Label.DesiredSize.Height, width, lead);
        }
        else if (IsStacked)
        {
            Label.Arrange(new Rect(0, 0, width, Label.DesiredSize.Height));
            double y = Label.DesiredSize.Height + Gap;
            Editor.Arrange(new Rect(0, y, Across(width), Editor.DesiredSize.Height));
            ArrangeUnder(0, y + Editor.DesiredSize.Height, width);
        }
        else
        {
            (double label, double editor) = Tops();
            Label.Arrange(new Rect(0, label, Sizes.FormLabel, Label.DesiredSize.Height));
            Editor.Arrange(new Rect(LabelColumn, editor, Across(width - LabelColumn), Editor.DesiredSize.Height));
            ArrangeUnder(LabelColumn, editor + Editor.DesiredSize.Height, width - LabelColumn);
        }
        return finalSize;
    }

    private IEnumerable<Control> Shown() => under.Where(line => line.IsVisible);

    /// <summary>Measures the lines under the editor in what the page has beside the row's start, less <paramref name="lead"/>,
    /// the width before the lines.</summary>
    /// <param name="room">What the page has beside the row's start.</param>
    /// <param name="lead">The width before the lines.</param>
    private void MeasureUnder(double room, double lead = 0)
    {
        foreach (Control line in Shown())
        {
            line.Measure(new Size(Math.Max(0, LineRoom(line, room) - lead), double.PositiveInfinity));
        }
    }

    private double UnderWidth() => Shown().Select(line => line.DesiredSize.Width).DefaultIfEmpty(0).Max();

    /// <summary>Lays the lines under the editor out from <paramref name="top"/>, each a gap below the one above.</summary>
    private void ArrangeUnder(double left, double top, double room, double lead = 0)
    {
        foreach (Control line in Shown())
        {
            top += Gap;
            double across = Math.Max(0, LineRoom(line, room) - lead);
            // A button's words stand inside its padding: the box starts left of the edge, so that the words are on it.
            double start = line is Button button ? left - button.Padding.Left - button.BorderThickness.Left : left;
            line.Arrange(new Rect(start, top, line is TextBlock ? across : Math.Min(across, line.DesiredSize.Width), line.DesiredSize.Height));
            top += line.DesiredSize.Height;
        }
    }

    /// <summary>What a line takes of <paramref name="room"/>: what the folder's files set (code, which reads badly cut in the
    /// middle of a phrase) takes the pane's room, the others up to where the widest editor ends.</summary>
    private double LineRoom(Control line, double room) => line == SaidOver ? room : Math.Min(room, Sizes.OptionEditor);

    /// <summary>Where the label and the editor beside it stand from the row's top: the label's first line centred on the
    /// editor, or the editor on it where the label's line is the taller. Beside an editor of several lines set at the top
    /// (<see cref="IFirstLine"/>), the label's line is centred on the editor's first.</summary>
    private (double Label, double Editor) Tops()
    {
        double centre = Label.Margin.Top + Label.Padding.Top + (Label.TextLayout.TextLines is [{ } line, ..] ? line.Height : 0) / 2;
        if (Editor is IFirstLine { } lines && Editor.VerticalAlignment == VerticalAlignment.Top)
        {
            double top = lines.FirstLineCentre - centre;
            return (Math.Max(0, top), Math.Max(0, -top));
        }
        double middle = Math.Max(centre, Editor.DesiredSize.Height / 2);
        return (middle - centre, middle - (Editor.DesiredSize.Height / 2));
    }

    private double Below() => Shown().Sum(line => Gap + line.DesiredSize.Height);

    /// <summary>The editor's width in the room it has: up to its most width where it stretches to one, else its own.</summary>
    private double Across(double room) =>
        Editor.HorizontalAlignment == HorizontalAlignment.Stretch && double.IsFinite(Editor.MaxWidth)
            ? Math.Min(room, Editor.MaxWidth + Editor.Margin.Left + Editor.Margin.Right)
            : Math.Min(room, Editor.DesiredSize.Width);
}

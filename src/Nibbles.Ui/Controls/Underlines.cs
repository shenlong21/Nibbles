using Avalonia;
using Avalonia.Media;
using Nibbles.Core.Text;

namespace Nibbles.Ui;

/// <summary>The line under a marked range. Each severity has a shape of its own as well as its colour, so an error, a warning
/// and a hint are told apart without colour: an error a wave, a warning dashes, a hint dots, from the strongest to the
/// weakest.</summary>
public static class Underlines
{
    private const double WaveStep = 2.5;
    private const double Dash = 4;
    private const double Gap = 2;
    private const double Dot = 1;

    /// <summary>The brush a severity is drawn in, as the theme has it.</summary>
    public static string BrushKey(Severity severity) => severity switch
    {
        Severity.Error => BrushKeys.DiagnosticError,
        Severity.Warning => BrushKeys.DiagnosticWarning,
        _ => BrushKeys.DiagnosticHint,
    };

    /// <summary>Draws the underline of a range that is <paramref name="rect"/> on screen.</summary>
    public static void Draw(DrawingContext context, Rect rect, Severity severity, IBrush brush)
    {
        Pen pen = new(brush, Hairlines.Width);
        double left = rect.Left;
        double right = rect.Left + Math.Max(rect.Width, WaveStep * 3);
        double bottom = rect.Bottom;
        switch (severity)
        {
            case Severity.Error:
                StreamGeometry wave = new();
                using (StreamGeometryContext path = wave.Open())
                {
                    path.BeginFigure(new Point(left, bottom), false);
                    bool up = true;
                    for (double x = left + WaveStep; x < right + WaveStep; x += WaveStep, up = !up)
                    {
                        path.LineTo(new Point(x, bottom - (up ? WaveStep : 0)));
                    }
                    path.EndFigure(false);
                }
                context.DrawGeometry(null, pen, wave);
                break;
            case Severity.Warning:
                Pen dashed = new(brush, Hairlines.Width, new DashStyle([Dash / Hairlines.Width, Gap / Hairlines.Width], 0));
                context.DrawLine(dashed, new Point(left, bottom - Hairlines.Width), new Point(right, bottom - Hairlines.Width));
                break;
            default:
                Pen dotted = new(brush, Dot, new DashStyle([Dot, Gap], 0), PenLineCap.Round);
                context.DrawLine(dotted, new Point(left, bottom - Hairlines.Width), new Point(right, bottom - Hairlines.Width));
                break;
        }
    }
}

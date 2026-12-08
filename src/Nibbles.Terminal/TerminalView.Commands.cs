using Avalonia;
using Avalonia.Media;

namespace Nibbles.Terminal;

/// <summary>The commands a shell marked: a bar beside each one's prompt, red where it failed, and stepping from one to the
/// next.</summary>
public sealed partial class TerminalView
{
    private const double MarkWidth = 3;

    private IBrush ranMark = Brushes.Transparent;
    private IBrush failedMark = Brushes.Transparent;

    /// <summary>Whether there is a command to step to.</summary>
    public bool HasCommands => session is { Screen.IsAlternate: false } && Run().Any();

    private IEnumerable<ShellCommand> Run() => session?.Screen.Commands.Where(command => command.Ran || command.Entered) ?? [];

    /// <summary>Scrolls to the command above the view (-1) or below its top (1), and past the last back to the end.</summary>
    public void StepCommand(int by)
    {
        if (session is null)
        {
            return;
        }
        long top = TopLine;
        ShellCommand? to = by < 0 ? Run().LastOrDefault(command => command.Prompt < top && command.Prompt >= session.Screen.FirstLine)
            : Run().FirstOrDefault(command => command.Prompt > top);
        if (to is not null)
        {
            ScrollTo(to.Prompt);
        }
        else if (by > 0)
        {
            ScrollTo(session.Screen.ScreenTop);
        }
        InvalidateVisual();
    }

    /// <summary>The mark of a command whose prompt is on this line, in the room left of the text.</summary>
    private void DrawCommandMark(DrawingContext context, long line, double y)
    {
        foreach (ShellCommand command in Run())
        {
            if (command.Prompt == line)
            {
                context.FillRectangle(command.Status is null or 0 ? ranMark : failedMark, new Rect(0, y, MarkWidth, cellHeight));
            }
        }
    }
}

using Avalonia.Controls;
using Avalonia.Threading;

namespace Nibbles.Ui;

/// <summary>A button that copies something, and says so: its words give way to "Copied" for a moment, so the person knows
/// it was done without looking for the clipboard. What it copies is the click's handler's; this is only how it looks.</summary>
public sealed class CopyButton : Button
{
    private readonly DispatcherTimer reset = new() { Interval = Timing.Confirmed };
    private string label = "Copy";

    public CopyButton()
    {
        Classes.Add(StyleClasses.Flat);
        FontSize = TextSizes.Caption;
        Content = label;
        reset.Tick += (_, _) =>
        {
            reset.Stop();
            Content = label;
        };
        Click += (_, _) =>
        {
            Content = "Copied";
            reset.Stop();
            reset.Start();
        };
    }

    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>The words it has when nothing was just copied ("Copy password").</summary>
    public string Label
    {
        get => label;
        set
        {
            label = value;
            if (!reset.IsEnabled)
            {
                Content = value;
            }
        }
    }
}

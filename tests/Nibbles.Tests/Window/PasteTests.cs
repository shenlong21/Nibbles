using Avalonia.Input;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A paste reads the clipboard in work the editor holds through <c>BackgroundWork</c>, which needs the app to have
/// installed the UI thread's post as it starts. Once it had not, and a paste ended the window.</summary>
public sealed class PasteTests
{
    private const string Command = "sudo dmesg | grep -iE 'uvc|usb 3-6'";

    [Fact]
    public Task Ctrl_V_pastes_the_clipboards_text_and_the_window_stays() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "");
        Assert.True(await ClipboardText.CopyAsync(rig.Window, Command));

        await rig.Press(PhysicalKey.V, RawInputModifiers.Control);

        await Headless.Until(() => rig.Text == Command, "the clipboard's text to be pasted");
    });

    [Fact]
    public Task Plain_paste_keeps_the_clipboards_indentation_where_Paste_fixes_it() => Headless.Run(async () =>
    {
        const string clip = "if (x) {\n        deep();\n}";
        const string start = "function a() {\n    \n}\n";
        using Rig rig = await Rig.Open("a.js", start);
        int at = start.IndexOf("    \n", StringComparison.Ordinal) + 4;
        Assert.True(await ClipboardText.CopyAsync(rig.Window, clip));

        rig.CaretTo(at);
        await rig.Press(PhysicalKey.V, RawInputModifiers.Control);
        await Headless.Until(() => rig.Text != start, "Paste to paste");
        string fixedText = rig.Text;
        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);
        await Headless.Until(() => rig.Text == start, "the paste to be undone");

        // From the palette: its key, Ctrl+Alt+Shift+V, is AltGr's on Windows, which a headless window cannot tell from it.
        rig.CaretTo(at);
        await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type("Paste as Plain Text");
        await rig.Press(PhysicalKey.Enter);
        await Headless.Until(() => rig.Text != start, "Paste as Plain Text to paste");

        Assert.Equal(start[..at] + clip + start[at..], rig.Text);
        Assert.NotEqual(fixedText, rig.Text);
    });
}

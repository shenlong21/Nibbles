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
}

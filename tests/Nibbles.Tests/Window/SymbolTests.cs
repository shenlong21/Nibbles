using Avalonia.Input;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Go to Symbol over a file's own names.</summary>
public sealed class SymbolTests
{
    [Fact]
    public Task A_symbol_picked_by_typing_takes_the_caret_there_and_back_returns() => Headless.Run(async () =>
    {
        string text = "# Start\n\none\n\ntwo\n\n## Finish line\n\nend\n";
        using Rig rig = await Rig.Open("a.md", text);

        await rig.Press(PhysicalKey.O, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        rig.Shot("go-to-symbol");
        await rig.Type("Finish");
        await rig.Press(PhysicalKey.Enter);

        await Headless.Until(() => rig.Editor.CaretPosition.Line == 6, "the heading");
        await rig.Press(PhysicalKey.ArrowLeft, RawInputModifiers.Alt);
        await Headless.Until(() => rig.Editor.CaretPosition.Line == 0, "back where it was");
    });
}

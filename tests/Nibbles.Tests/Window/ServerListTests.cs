using Nibbles.App.Results;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Core.Lsp;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Go to Symbol and Find Usages against the real language servers, where they are installed.</summary>
public sealed class ServerListTests
{
    [Theory]
    [InlineData("a.sh", "greet() {\n  echo hi\n}\n\ngreet\ngreet\n", 0)]
    [InlineData("a.ps1", "function Get-Hello {\n  'hi'\n}\n\nGet-Hello\nGet-Hello\n", 9)]
    public Task A_server_names_the_symbols_and_where_one_is_used(string name, string text, int column) => Headless.Run(async () =>
    {
        if (LspServers.For(name)?.Find() is null)
        {
            return;
        }
        using Rig rig = await Rig.Open(name, text);
        EditorTab tab = rig.Window.GetVisualDescendants().OfType<ListBoxItem>().Select(item => item.DataContext).OfType<EditorTab>().First();
        await Headless.Until(() => tab.Language is { State: LspState.Ready }, "the server to be ready");

        // A server just given a file may answer with nothing before it has read it.
        for (int i = 0; i < 50 && (await tab.SymbolsAsync()).Count == 0; i++)
        {
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
        }
        Assert.NotEmpty(await tab.SymbolsAsync());
        rig.CaretTo(column + 1);
        await rig.Press(PhysicalKey.F12, RawInputModifiers.Shift);
        await Headless.Until(() => Rows(rig) >= 2, "the usages to be listed");
        rig.Shot("usages-" + name[2..]);
    });

    /// <summary>How many found lines the Find window lists.</summary>
    private static int Rows(Rig rig) => rig.Find<ResultsView>()?.GetVisualDescendants().OfType<ListBox>().Single()
        .Items.OfType<FoundRow>().Count(row => !row.IsFile) ?? 0;
}

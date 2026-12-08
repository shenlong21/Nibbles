using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Editor;
using Passenger.Editor;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The inline diff: the file as it is, edited in place, with the removed lines shown but not editable.</summary>
public sealed class DiffTests
{
    private static readonly DiffLine[] Diff =
    [
        new(DiffKind.Same, "$a = 1", 1, 1),
        new(DiffKind.Removed, "$b = 2", 2, null),
        new(DiffKind.Added, "$b = 3", null, 2),
        new(DiffKind.Same, "$c = 4", 3, 3),
    ];

    [Fact]
    public Task ARemovedLineCannotBeEditedAndTheOthersAreSaved() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n$b = 3\n$c = 4\n");
        DiffTab tab = new(rig.PathOf("a.ps1"), new GitChange("a.ps1", 'M'), staged: false, 13);
        Avalonia.Controls.Window window = new() { Width = 520, Height = 220, Content = tab.View };
        window.Show();
        tab.Show(Diff, "No changes.");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        Rig.Shot(window, "diff");
        CodeEditor editor = (CodeEditor)((Avalonia.Controls.Panel)tab.View).Children[^1];
        string shown = editor.Text;

        // At the start of the removed line.
        editor.ApplyEdits([new TextEdit(shown.IndexOf("$b = 2", StringComparison.Ordinal), 0, "x")]);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Equal(shown, editor.Text);

        // At the end of the added one.
        editor.ApplyEdits([new TextEdit(editor.Text.IndexOf("$b = 3", StringComparison.Ordinal) + 6, 0, "0")]);
        tab.Save();

        Assert.Equal("$a = 1\n$b = 30\n$c = 4\n", File.ReadAllText(rig.PathOf("a.ps1")));
        window.Close();
    });
}

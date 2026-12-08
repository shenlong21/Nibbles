using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.History;
using Nibbles.Core.History;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>Local History of a file outside Git: what was there is listed, compared and put back.</summary>
public sealed class HistoryTests
{
    [Fact]
    public Task An_earlier_version_is_compared_and_restored() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.sh", "echo one\necho two\n");
        await rig.Click(Stripe(rig, IconKeys.History));
        await Headless.Until(() => rig.Find<HistoryView>() is not null && Versions(rig).Count == 1, "the file as opened");

        rig.Editor.Document.SetText("echo three\necho two\n", rig.Editor.Selections);
        await Headless.Until(() => Versions(rig).Count == 2, "the save to be kept");
        File.WriteAllText(rig.PathOf("a.sh"), "echo outside\n");
        await Headless.Until(() => rig.Text == "echo outside\n" && Versions(rig).Count == 3, "the other program's change");
        Assert.Equal([VersionKind.ChangedOutside, VersionKind.Saved, VersionKind.Opened], Versions(rig).Select(version => version.Kind));

        // Listed again with nothing new, the rows stay the rows they were: one replaced under a press loses the click.
        Control oldest = (Control)List(rig).ContainerFromIndex(2)!;
        rig.Find<HistoryView>()!.Show([.. Versions(rig)], "none");
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.Same(oldest, List(rig).ContainerFromIndex(2));

        await rig.Click(oldest);
        await Headless.Until(() => Buttons(rig, "Restore this version").Any(), "the comparison");
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        rig.Shot("local-history");
        // A comparison says which file it is of, as an editor does.
        Assert.Contains(rig.Window.GetVisualDescendants().OfType<PathCrumbs>().Single().GetVisualDescendants().OfType<TextBlock>(),
            block => block.Text == "a.sh");

        await rig.Click(Buttons(rig, "Restore this version").Single());
        await Headless.Until(() => File.ReadAllText(rig.PathOf("a.sh")) == "echo one\necho two\n", "the first text back on disk");
        await Headless.Until(() => Versions(rig) is [{ Kind: VersionKind.Restored }, ..], "the restore to be kept");

        await rig.Press(PhysicalKey.Z, RawInputModifiers.Control);
        await Headless.Until(() => rig.Text == "echo outside\n", "the restore undone");
    });

    private static ListBox List(Rig rig) => rig.Find<HistoryView>()!.GetVisualDescendants().OfType<ListBox>().Single(list => list.IsEffectivelyVisible);

    private static List<FileVersion> Versions(Rig rig) => [.. List(rig).Items.OfType<FileVersion>()];

    private static IEnumerable<Button> Buttons(Rig rig, string words) => rig.Window.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible && Equals(button.Content, words));

    private static Button Stripe(Rig rig, string icon) => rig.Find<Stripe>()!.GetVisualDescendants().OfType<Button>()
        .Single(button => button.GetVisualDescendants().OfType<PathIcon>().Any(each => each.Data == Icons.Get(icon)));
}

using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.SourceControl;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The status bar's count of the repository's changes (R5): a pencil and the number, the words in the tip.</summary>
public sealed class StatusChangesTests
{
    [Fact]
    public Task Changes_show_as_a_pencil_and_their_count_with_the_words_in_the_tip() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "one\n");
        Git(rig, "init", "-q");
        Git(rig, "config", "core.autocrlf", "false");
        Git(rig, "config", "user.name", "Test");
        Git(rig, "config", "user.email", "test@example.invalid");
        Git(rig, "config", "commit.gpgsign", "false");
        Git(rig, "add", "a.txt");
        Git(rig, "commit", "-q", "-m", "first");
        File.WriteAllText(rig.PathOf("a.txt"), "changed\n");
        File.WriteAllText(rig.PathOf("b.txt"), "b\n");
        File.WriteAllText(rig.PathOf("c.txt"), "c\n");

        // The Source Control window reads the repository, as opening it does, and the bar follows.
        await rig.Press(PhysicalKey.G, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => Changes(rig) is not null, "the pencil to show");
        StatusItem item = Changes(rig)!;

        Assert.Equal(["3"], item.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text));
        string tip = ToolTip.GetTip(item)?.ToString() ?? string.Empty;
        Assert.Contains("3 changes", tip);
        Assert.Contains("Source Control", tip);
        rig.Shot("status-changes");

        // A click shows Source Control, as it did: put away first, so that the click is what shows it.
        await rig.Press(PhysicalKey.E, RawInputModifiers.Control | RawInputModifiers.Shift);
        await Headless.Until(() => rig.Find<PanelView>() is not GitPanel, "Source Control to be put away");
        await rig.Click(item);
        await Headless.Until(() => rig.Find<PanelView>() is GitPanel, "Source Control to show");
    });

    private static StatusItem? Changes(Rig rig) => rig.Window.GetVisualDescendants().OfType<StatusItem>().FirstOrDefault(item =>
        item.IsEffectivelyVisible && item.GetVisualDescendants().OfType<PathIcon>().Any(icon => Equals(icon.Data, Icons.Get(IconKeys.Edit))));

    internal static void Git(Rig rig, params string[] arguments)
    {
        ProcessStartInfo start = new("git") { WorkingDirectory = Path.GetDirectoryName(rig.PathOf("a.txt")), RedirectStandardOutput = true };
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }
        using Process process = Process.Start(start)!;
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
    }
}

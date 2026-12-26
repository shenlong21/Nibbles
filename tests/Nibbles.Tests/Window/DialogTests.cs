using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.Core.State;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>About, Go to Line, Clone Repository, where a folder opens, and asking before a delete.</summary>
public sealed class DialogTests
{
    /// <summary>Work that ends after its window has closed (a Git command that fails) has nobody left to tell or ask: it is let
    /// go, where showing a dialog over a closed window would throw where nothing catches it.</summary>
    [Fact]
    public Task A_dialog_for_a_window_that_has_closed_is_let_go_and_answers_as_cancelled() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Avalonia.Controls.Window closed = rig.Window;
        closed.Close();

        await Dialogs.TellAsync(closed, "Git", "It failed.");
        Assert.Null(await Dialogs.AskAsync(closed, "New Branch", string.Empty));
        Assert.False(await Dialogs.ConfirmAsync(closed, "Delete Branch", "Delete it?", "Delete"));
    });

    [Fact]
    public Task About_says_which_copy_this_is() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        await Command(rig, "About Nibbles");
        Avalonia.Controls.Window about = await Dialog(rig);

        Assert.Contains(about.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text!.StartsWith("Nibbles "));
        Rig.Shot(about, "about");
        about.Close();
    });

    [Fact]
    public Task Clone_waits_for_an_address_and_a_folder() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");

        await Command(rig, "Clone Repository");
        Avalonia.Controls.Window clone = await Dialog(rig);
        Button go = Named(clone, "Clone");
        Assert.False(go.IsEnabled);
        clone.KeyTextInput("https://example.invalid/owner/name.git");
        await Headless.Until(() => go.IsEnabled, "Clone to be offered");
        Rig.Shot(clone, "clone");
        clone.Close();
    });

    [Fact]
    public Task Opening_another_folder_with_files_open_asks_where() => Headless.Run(async () =>
    {
        string other = Directory.CreateTempSubdirectory("nibbles-other-").FullName;
        using Rig rig = await Rig.Open("a.txt", "a\n");
        rig.Window.Restore(new Session { Recent = [other] });

        await Command(rig, Path.GetFileName(other), fromProject: true);
        Avalonia.Controls.Window asked = await Dialog(rig);
        Rig.Shot(asked, "open-where");
        Click(asked, Named(asked, "This Window"));

        await Headless.Until(() => rig.Window.GetVisualDescendants().OfType<TextBlock>()
            .Any(text => text.Name == "ProjectName" && text.Text == Path.GetFileName(other)), "that folder to open");
    });

    [Fact]
    public Task A_delete_asks_and_can_be_told_not_to() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        await Headless.Until(() => Row(rig) is { Bounds.Height: > 0 }, "the file in the tree");
        rig.Find<TreeView>()!.SelectedItem = Row(rig)!.DataContext;
        Row(rig)!.Focus();
        await Headless.Pass(TimeSpan.FromMilliseconds(20));

        await rig.Press(PhysicalKey.Delete);
        Avalonia.Controls.Window asked = await Dialog(rig);
        // Only where it can be taken back is there a way not to be asked.
        Assert.Equal(OperatingSystem.IsWindows(), asked.GetVisualDescendants().OfType<CheckBox>().Any());
        Rig.Shot(asked, "delete");
        asked.Close();
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        Assert.True(File.Exists(rig.PathOf("a.txt")));
    });

    [Fact]
    public Task A_refused_line_shows_under_the_box_and_Enter_does_nothing_until_it_is_mended() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a\n");
        Task<string?> asked = Dialogs.AskAsync(rig.Window, "Arguments", "--name 'Bob",
            line => line.Count(c => c == '\'') % 2 == 1 ? "A quote is not closed." : null, wholeSelected: true);
        Avalonia.Controls.Window dialog = await Dialog(rig);
        TextBox box = dialog.GetVisualDescendants().OfType<TextBox>().Single();
        Assert.Contains(dialog.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "A quote is not closed.");
        Rig.Shot(dialog, "ask-refused");

        Click(dialog, Named(dialog, "OK"));
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.False(asked.IsCompleted);

        box.Text = "--name 'Bob'";
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        Assert.DoesNotContain(dialog.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "A quote is not closed.");
        Click(dialog, Named(dialog, "OK"));
        Assert.Equal("--name 'Bob'", await asked);
    });

    [Fact]
    public Task A_name_is_selected_without_its_extension_unless_the_whole_is_asked_for() => Headless.Run(async () =>
    {
        foreach ((bool whole, string selected) in new[] { (false, "run"), (true, "run.sh") })
        {
            using Rig rig = await Rig.Open("a.txt", "a\n");
            Task<string?> asked = Dialogs.AskAsync(rig.Window, "Name", "run.sh", wholeSelected: whole);
            Avalonia.Controls.Window dialog = await Dialog(rig);
            TextBox box = dialog.GetVisualDescendants().OfType<TextBox>().Single();
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.Equal(selected, box.SelectedText);
            dialog.Close();
            Assert.Null(await asked);
            await Headless.Until(() => rig.Window.OwnedWindows.Count == 0, "the dialog to close");
        }
    });

    [Fact]
    public Task Never_again_takes_the_words_it_is_given() => Headless.Run(async () =>
    {
        await Task.CompletedTask;
        Assert.Equal("Don't ask again", Dialogs.NeverAgain().Content);
        Assert.Equal("Don't ask again for web-1", Dialogs.NeverAgain("Don't ask again for web-1").Content);
    });

    private static TreeViewItem? Row(Rig rig) => rig.Window.GetVisualDescendants().OfType<TreeViewItem>().FirstOrDefault(row => row.IsEffectivelyVisible);

    private static async Task<Avalonia.Controls.Window> Dialog(Rig rig)
    {
        await Headless.Until(() => rig.Window.OwnedWindows.Count == 1, "a dialog");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        return rig.Window.OwnedWindows[0];
    }

    private static Button Named(Avalonia.Controls.Window window, string words) =>
        window.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, words));

    private static void Click(Avalonia.Controls.Window window, Control control)
    {
        Point at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
    }

    /// <summary>Picks from the command palette, or from the project button's list.</summary>
    private static async Task Command(Rig rig, string name, bool fromProject = false)
    {
        if (fromProject)
        {
            await rig.Click(rig.Window.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "ProjectButton"));
        }
        else
        {
            await rig.Press(PhysicalKey.P, RawInputModifiers.Control | RawInputModifiers.Shift);
        }
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        await rig.Type(name);
        await rig.Press(PhysicalKey.Enter);
    }
}

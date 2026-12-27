using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.App.Docking;
using Nibbles.App.SourceControl;
using Nibbles.Core.SourceControl;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The window at sizes a small screen gives it: nothing drawn over anything else, and nothing that is wanted out of
/// view.</summary>
public sealed class SmallWindowTests
{
    [Theory]
    [InlineData("Phosphor", 720)]
    [InlineData("Bonbon", 720)]
    [InlineData("Phosphor", 400)]
    public Task A_stripes_buttons_stand_apart_and_inside_it(string theme, double height) => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One\n");
        try
        {
            rig.Window.Height = height;
            rig.Window.ChooseTheme(theme);
            await Headless.Pass(TimeSpan.FromMilliseconds(400));
            rig.Shot($"small-stripe-{theme.ToLowerInvariant()}-{height}");
            Stripe stripe = rig.Find<Stripe>()!;
            Rect room = rig.Of(stripe);
            (string Name, Rect At)[] buttons = [.. stripe.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible)
                .Select(button => (ToolTip.GetTip(button) as string ?? "?", rig.Of(button))).OrderBy(button => button.Item2.Top)];
            Assert.True(buttons.Length > 1);
            foreach (((string Name, Rect At) above, (string Name, Rect At) below) in buttons.Zip(buttons.Skip(1)))
            {
                Assert.True(below.At.Top >= above.At.Bottom, $"{below.Name} starts at {below.At.Top}, over {above.Name}, which ends at {above.At.Bottom}.");
            }
            Assert.True(buttons[0].At.Top >= room.Top && buttons[^1].At.Bottom <= room.Bottom, "A button is outside the stripe.");
            // At 720 the font the system has for the theme decides whether the names fit; at 400 none lets them.
            if (height <= 400)
            {
                Assert.All(stripe.GetVisualDescendants().OfType<StripeFace>(), face => Assert.False(face.Named));
            }

            // The names come back once they fit.
            rig.Window.Height = 1200;
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.All(stripe.GetVisualDescendants().OfType<StripeFace>(), face => Assert.True(face.Named));
            rig.Shot($"tall-stripe-{theme.ToLowerInvariant()}");
        }
        finally
        {
            rig.Window.ChooseTheme("Passenger");
        }
    });

    // Found in review: the names were measured afresh in the new theme's font, and the stripe, showing icons, was not told.
    // The font is made larger and put back here, as which fonts a theme gets differs from one system to the next.
    [Fact]
    public Task Names_that_fit_in_the_next_themes_font_come_back_with_it() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.md", "# One\n");
        try
        {
            rig.Window.Height = 1200;
            rig.Window.ChooseTheme("Slate");
            await Headless.Pass(TimeSpan.FromMilliseconds(400));
            StripeFace[] faces = [.. rig.Find<Stripe>()!.GetVisualDescendants().OfType<StripeFace>()];
            Assert.True(faces.Length > 1);
            Assert.All(faces, face => Assert.True(face.Named));
            TextBlock[] names = [.. faces.SelectMany(face => face.GetVisualDescendants().OfType<TextBlock>())];

            foreach (TextBlock name in names)
            {
                name.FontSize = 60;
            }
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.All(faces, face => Assert.False(face.Named));

            foreach (TextBlock name in names)
            {
                name.ClearValue(TextBlock.FontSizeProperty);
            }
            await Headless.Pass(TimeSpan.FromMilliseconds(200));
            Assert.All(faces, face => Assert.True(face.Named));
        }
        finally
        {
            rig.Window.ChooseTheme("Passenger");
        }
    });

    [Fact]
    public Task A_diffs_notice_is_read_whole_and_its_buttons_reached_beside_the_side_panel() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.ps1", "$a = 1\n$b = 3\n");
        rig.Window.Width = 640;
        rig.Window.Height = 480;
        DiffTab tab = new(rig.PathOf("a.ps1"), new GitChange("a.ps1", 'M'), staged: false, new Nibbles.Editor.EditorLook(13, 1.4, false, true, true, false));
        ((ISourceControlHost)rig.Window).Show(tab);
        tab.Show([new(DiffKind.Same, "$a = 1", 1, 1), new(DiffKind.Removed, "$b = 2", 2, null), new(DiffKind.Added, "$b = 3", null, 2)], "No changes.");
        await Headless.Pass(TimeSpan.FromMilliseconds(400));
        rig.Shot("small-diff-notice");
        Banner banner = tab.View.GetVisualDescendants().OfType<Banner>().Single();
        Rect room = rig.Of(banner);
        Assert.InRange(room.Width, 200, 400);
        TextBlock words = banner.GetVisualDescendants().OfType<TextBlock>().First(text => text.TextWrapping == Avalonia.Media.TextWrapping.Wrap);
        Assert.True(words.Bounds.Width >= room.Width / 2, $"The words have {words.Bounds.Width} of {room.Width}.");
        Assert.True(words.Bounds.Height >= words.TextLayout.Height, $"The words are {words.TextLayout.Height} high in {words.Bounds.Height}.");
        Button[] buttons = [.. banner.GetVisualDescendants().OfType<Button>()];
        Assert.Equal(3, buttons.Length);
        foreach (Button button in buttons)
        {
            Assert.True(room.Contains(rig.Of(button)), $"{button.Content} at {rig.Of(button)} is not inside {room}.");
            Assert.False(rig.Of(button).Intersects(rig.Of(words)), $"{button.Content} is over the words.");
        }
    });
}

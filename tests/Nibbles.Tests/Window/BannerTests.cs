using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary><c>Banner</c>: a line of words over a file, its actions at its right.</summary>
public sealed class BannerTests
{
    // Found in the sudo saves' pictures: wrapped words ran right up to the first button.
    [Fact]
    public Task Wrapped_words_keep_a_gap_before_the_first_action() => Headless.Run(async () =>
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Light" }.ApplyTheme(Avalonia.Application.Current!);
        Banner banner = new();
        Avalonia.Controls.Window window = new() { Content = new DockPanel { Children = { banner } }, Width = 520, Height = 120 };
        window.Show();
        banner.Show(
            "You may not write web on user@example.test (Permission denied). Your edits are kept. A sudoers file is saved only after visudo checks it.",
            BannerKind.Warning,
            ("Save with sudo…", () => { }),
            ("Save Again", () => { }));
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        try
        {
            TextBlock words = banner.GetVisualDescendants().OfType<TextBlock>().First(text => text.TextWrapping == Avalonia.Media.TextWrapping.Wrap);
            Button first = banner.GetVisualDescendants().OfType<Button>().First();
            double wordsRight = words.TranslatePoint(new Avalonia.Point(words.Bounds.Width, 0), banner)!.Value.X;
            double buttonLeft = first.TranslatePoint(new Avalonia.Point(0, 0), banner)!.Value.X;
            Assert.True(buttonLeft - wordsRight >= Gaps.Wide, $"The words end at {wordsRight} and the first button starts at {buttonLeft}.");
            Rig.Shot(window, "banner-wrapped");
        }
        finally
        {
            window.Close();
        }
    });
}

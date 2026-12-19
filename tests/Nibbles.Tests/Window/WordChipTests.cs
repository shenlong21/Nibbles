using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary><c>Tags.Word</c>: a state in words in a chip, beside a bar's path or on a tab.</summary>
public sealed class WordChipTests
{
    private const string Words = "Saved with sudo";
    private const string Tip = "Saved with sudo: the file keeps its owner";

    private static async Task<(Avalonia.Controls.Window Window, Border Chip)> Host(string appearance = "Dark")
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = appearance }.ApplyTheme(Avalonia.Application.Current!);
        Border chip = Tags.Word(Words, Tip);
        Border key = Tags.Key("Ctrl+S");
        Avalonia.Controls.Window window = new()
        {
            Content = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = Gaps.Normal, Children = { new TextBlock { Text = "/etc/hosts" }, chip, key } },
            Width = 320,
            Height = 60,
        };
        window.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
        return (window, chip);
    }

    [Fact]
    public Task A_word_chip_shows_its_words_in_the_chip_class_with_its_tip() => Headless.Run(async () =>
    {
        (Avalonia.Controls.Window window, Border chip) = await Host();
        try
        {
            Assert.Contains(StyleClasses.WordChip, chip.Classes);
            Assert.Equal(Words, chip.GetVisualDescendants().OfType<TextBlock>().Single().Text);
            Assert.Equal(Tip, ToolTip.GetTip(chip));
            Assert.True(chip.Bounds.Width > 0 && chip.Bounds.Height > 0);
            Assert.NotEqual(0, chip.BorderThickness.Left);
            Assert.NotNull(chip.BorderBrush);
            Rig.Shot(window, "word-chip");
        }
        finally
        {
            window.Close();
        }
    });

    // Found in review: the words took AccentTextBrush (the words on an accent fill), white on white in light.
    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task A_word_chips_words_stand_out_from_the_panel_in_each_appearance(string appearance) => Headless.Run(async () =>
    {
        (Avalonia.Controls.Window window, Border chip) = await Host(appearance);
        try
        {
            TextBlock words = chip.GetVisualDescendants().OfType<TextBlock>().Single();
            Avalonia.Media.Color text = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(words.Foreground).Color;
            Avalonia.Application app = Avalonia.Application.Current!;
            Assert.True(app.TryFindResource(Nibbles.Core.Theming.BrushKeys.Panel, app.ActualThemeVariant, out object? found));
            Avalonia.Media.Color panel = Assert.IsAssignableFrom<Avalonia.Media.ISolidColorBrush>(found).Color;
            int distance = Math.Abs(text.R - panel.R) + Math.Abs(text.G - panel.G) + Math.Abs(text.B - panel.B);
            Assert.True(distance > 150, $"The chip's words ({text}) are too near the panel ({panel}) in {appearance}.");
            Rig.Shot(window, $"word-chip-{appearance.ToLowerInvariant()}");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void A_word_chip_without_a_tip_has_none()
    {
        Assert.Null(ToolTip.GetTip(Tags.Word("Read only")));
    }
}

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

    private static async Task<(Avalonia.Controls.Window Window, Border Chip)> Host()
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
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

    [Fact]
    public void A_word_chip_without_a_tip_has_none()
    {
        Assert.Null(ToolTip.GetTip(Tags.Word("Read only")));
    }
}

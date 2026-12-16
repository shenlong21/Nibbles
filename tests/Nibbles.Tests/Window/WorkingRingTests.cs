using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

public sealed class WorkingRingTests
{
    private static double Angle(WorkingRing ring) => ((RotateTransform)ring.RenderTransform!).Angle;

    [Fact]
    public Task The_ring_turns_while_it_shows_and_the_turning_raises_no_error() => Headless.Run(async () =>
    {
        WorkingRing ring = new();
        Avalonia.Controls.Window window = new() { Content = ring, Width = 100, Height = 100 };
        window.Show();

        double first = Angle(ring);
        await Headless.Until(() => Angle(ring) != first, "the ring to turn");

        ring.IsVisible = false;
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        double stopped = Angle(ring);
        await Headless.Pass(TimeSpan.FromMilliseconds(300));
        Assert.Equal(stopped, Angle(ring));
        window.Close();
    });

    [Fact]
    public Task An_empty_state_shows_the_ring_over_its_words_while_working_and_says_takes_it_away() => Headless.Run(async () =>
    {
        Nibbles.App.Themes.Load();
        new Nibbles.App.Settings { Theme = "Passenger", Appearance = "Dark" }.ApplyTheme(Avalonia.Application.Current!);
        EmptyState state = new();
        Avalonia.Controls.Window window = new() { Content = state, Width = 300, Height = 200 };
        window.Show();
        try
        {
            state.Working("Connecting…");
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            WorkingRing ring = state.GetVisualDescendants().OfType<WorkingRing>().Single();
            Assert.True(ring.IsEffectivelyVisible);
            Assert.Contains(state.GetVisualDescendants().OfType<TextBlock>(), words => words.Text == "Connecting…" && words.IsEffectivelyVisible);
            Rig.Shot(window, "empty-state-working");

            state.Say("Nothing here");
            await Headless.Pass(TimeSpan.FromMilliseconds(50));
            Assert.False(ring.IsEffectivelyVisible);
        }
        finally
        {
            window.Close();
        }
    });
}

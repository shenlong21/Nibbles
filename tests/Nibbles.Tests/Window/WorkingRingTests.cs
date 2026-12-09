using Avalonia.Media;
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
}

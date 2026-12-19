using System.Reflection;
using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SudoPasswordTests
{
    private static byte[] Held(SudoPassword password) =>
        (byte[])typeof(SudoPassword).GetField("bytes", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(password)!;

    [Fact]
    public void It_is_hidden_wherever_it_is_written()
    {
        using SudoPassword password = new("hunter2");

        Assert.Equal("(hidden)", password.ToString());
        Assert.DoesNotContain("hunter2", $"{password}", StringComparison.Ordinal);
    }

    [Fact]
    public void It_is_wiped_when_let_go_and_cannot_be_used_after()
    {
        SudoPassword password = new("hunter2");
        byte[] bytes = Held(password);
        Assert.NotEqual(0, bytes.Sum(b => b));

        password.Dispose();

        Assert.All(bytes, b => Assert.Equal(0, b));
        Assert.True(password.IsWiped);
    }

    [Fact]
    public void Forgetting_wipes_the_held_password_and_keeps_what_is_known_of_the_server()
    {
        SudoState state = new() { NoPassword = false };
        SudoPassword password = new("hunter2");
        byte[] bytes = Held(password);
        state.Hold(password);

        state.Forget();

        Assert.False(state.HasPassword);
        Assert.All(bytes, b => Assert.Equal(0, b));
        Assert.False(state.NoPassword);
    }

    [Fact]
    public void Holding_another_wipes_the_first_and_clearing_forgets_all()
    {
        SudoState state = new();
        SudoPassword first = new("one");
        SudoPassword second = new("two");
        byte[] firstBytes = Held(first);
        state.Hold(first);
        state.Hold(second);
        Assert.All(firstBytes, b => Assert.Equal(0, b));
        Assert.True(state.HasPassword);
        state.NoPassword = true;

        state.Clear();

        Assert.False(state.HasPassword);
        Assert.Null(state.NoPassword);
    }
}

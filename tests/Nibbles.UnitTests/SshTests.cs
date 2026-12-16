using Nibbles.Core.Remote;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class SshTests
{
    [Theory]
    [InlineData("Password:", true)]
    [InlineData("Password: ", true)]
    [InlineData("password:", true)]
    [InlineData("  Password  ", true)]
    [InlineData("me's password: ", true)]
    [InlineData("(me@example.com) Password: ", true)]
    [InlineData("Verification code:", false)]
    [InlineData("Old password:", false)]
    [InlineData("New password:", false)]
    [InlineData("Enter passphrase for key 'id_ed25519':", false)]
    [InlineData("Password for the vault:", false)]
    [InlineData("'s password:", false)]
    [InlineData("two words's password:", false)]
    [InlineData("", false)]
    public void IsPasswordPrompt_is_true_only_for_the_password_itself(string prompt, bool expected) =>
        Assert.Equal(expected, Ssh.IsPasswordPrompt(prompt));
}

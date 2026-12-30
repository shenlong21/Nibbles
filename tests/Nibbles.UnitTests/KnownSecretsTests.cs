using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Nibbles.Core.Remote;
using Nibbles.Core.State;
using Xunit;

namespace Nibbles.UnitTests;

/// <summary>Every secret here is made up, and each test's own: what is registered stays for the tests' whole run.</summary>
public sealed class KnownSecretsTests
{
    private const string Hidden = KnownSecrets.Hidden;

    private static string Base64(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    [Fact]
    public void A_secret_is_hidden_in_every_form_it_may_be_written_in()
    {
        const string Secret = "fake \"Otter\" <pa+ss>\\é/1";
        KnownSecrets.Add(Secret);
        string percent = Uri.EscapeDataString(Secret);
        string[] forms =
        [
            Secret,
            JsonEncodedText.Encode(Secret).ToString(),
            JsonEncodedText.Encode(Secret, JavaScriptEncoder.UnsafeRelaxedJsonEscaping).ToString(),
            JsonEncodedText.Encode(Secret).ToString().Replace("\\u00E9", "\\u00e9", StringComparison.Ordinal),
            percent,
            percent.ToLowerInvariant().Replace("otter", "Otter", StringComparison.Ordinal),
        ];
        foreach (string form in forms)
        {
            Assert.Equal($"said [{Hidden}] here", KnownSecrets.Mask($"said [{form}] here"));
        }
        Assert.StartsWith($"Basic {Hidden}", KnownSecrets.Mask($"Basic {Base64(Secret)} refused"));
        Assert.Equal($"Basic {Hidden} refused", KnownSecrets.Mask($"Basic {Base64(Secret).TrimEnd('=')} refused"));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void A_secret_broken_over_two_lines_is_hidden(string broken)
    {
        KnownSecrets.Add("fake-Heron-wrapped");

        Assert.Equal($"got {Hidden}{broken}next", KnownSecrets.Mask($"got fake-Her{broken}on-wrapped{broken}next"));
    }

    [Fact]
    public void Secrets_that_overlap_are_hidden_as_one_stretch()
    {
        KnownSecrets.Add("fakeAbcdef");
        KnownSecrets.Add("defGhijfake");

        Assert.Equal($"x {Hidden} y", KnownSecrets.Mask("x fakeAbcdefGhijfake y"));
        Assert.Equal($"x {Hidden} y", KnownSecrets.Mask("x fakeAbcdeffakeAbcdef y"));
    }

    [Fact]
    public void Pairs_of_characters_outside_the_basic_plane_stay_whole()
    {
        KnownSecrets.Add("fake\U0001F9A6\U0001F9A6end");
        KnownSecrets.Add("\U0001F980\U0001F980");

        Assert.Equal($"a {Hidden} b", KnownSecrets.Mask("a fake\U0001F9A6\U0001F9A6end b"));
        // Two characters, though four of a string's: hidden as a word only.
        Assert.Equal($"a {Hidden} b", KnownSecrets.Mask("a \U0001F980\U0001F980 b"));
        Assert.Equal("a\U0001F980\U0001F980b", KnownSecrets.Mask("a\U0001F980\U0001F980b"));
    }

    [Fact]
    public void A_secret_of_three_characters_or_fewer_is_hidden_only_as_a_word_of_its_own()
    {
        KnownSecrets.Add("q");
        KnownSecrets.Add("z9!");

        Assert.Equal($"quiet: ({Hidden}) {Hidden}.", KnownSecrets.Mask("quiet: (q) q."));
        Assert.Equal($"ab z9!x {Hidden}", KnownSecrets.Mask("ab z9!x z9!"));
        Assert.Equal("seq eq_q q2", KnownSecrets.Mask("seq eq_q q2"));
    }

    [Fact]
    public void An_empty_secret_is_nothing()
    {
        KnownSecrets.Add(string.Empty);
        KnownSecrets.Add(null as string);

        Assert.Equal("all of it", KnownSecrets.Mask("all of it"));
        Assert.Equal(string.Empty, KnownSecrets.Mask(string.Empty));
    }

    [Theory]
    [InlineData("to 'https://ann:made-up@example.invalid/a.git/' failed", "to 'https://(hidden)@example.invalid/a.git/' failed")]
    [InlineData("https://token-made-up@example.invalid", "https://(hidden)@example.invalid")]
    [InlineData("ssh://a:p@ss@example.invalid:22/x", "ssh://(hidden)@example.invalid:22/x")]
    [InlineData("http://ann:pa/ss@example.invalid/x", "http://(hidden)@example.invalid/x")]
    [InlineData("a://u@h.invalid and b://v@i.invalid", "a://(hidden)@h.invalid and b://(hidden)@i.invalid")]
    [InlineData("see http://example.invalid:8080/users and file:///tmp/a@b", "see http://example.invalid:8080/users and file:///tmp/a@b")]
    [InlineData("http://example.invalid:8080 was refused for a@b", "http://example.invalid:8080 was refused for a@b")]
    [InlineData("https://ann:12/34@example.invalid/x", "https://(hidden)@example.invalid/x")]
    [InlineData("https://ann:pa ss w@example.invalid/x and a@b", "https://(hidden)@example.invalid/x and a@b")]
    [InlineData("https://ann:12 34@example.invalid/x", "https://(hidden)@example.invalid/x")]
    [InlineData("https://ann:pa ss\nmail a@b", "https://ann:pa ss\nmail a@b")]
    [InlineData("http://[::1]:80/x@y, mail ann@example.invalid", "http://[::1]:80/x@y, mail ann@example.invalid")]
    public void The_user_and_password_of_an_address_are_hidden_registered_or_not(string words, string written) =>
        Assert.Equal(written, KnownSecrets.Mask(words));

    [Fact]
    public void What_is_too_long_to_search_is_left_out_with_no_part_of_a_secret_at_the_cut()
    {
        KnownSecrets.Add("Zanzibar-made-up-secret");
        string words = string.Concat(Enumerable.Repeat("Zanzibar-made-up-secret ", 5_000));

        string written = KnownSecrets.Mask(words);

        Assert.DoesNotContain("Z", written, StringComparison.Ordinal);
        Assert.Contains(Hidden, written);
        Assert.EndsWith("more characters left out)", written);
        Assert.True(written.Length < 20_000);
    }

    [Fact]
    public void An_address_cut_before_it_ends_is_hidden()
    {
        string password = string.Concat(Enumerable.Repeat("Xylophone", 3_000));

        string written = KnownSecrets.Mask($"to https://user:{password}@example.invalid failed");

        Assert.StartsWith($"to https://{Hidden} (", written);
        Assert.DoesNotContain("Xyl", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_long_text_with_many_secrets_of_different_lengths_is_masked_quickly()
    {
        for (int length = 20; length < 40; length++)
        {
            KnownSecrets.Add($"fake%{new string('k', length)}");
        }
        string words = string.Concat(Enumerable.Repeat("words with %2f and \\u00e9 in them\r\n", 30_000));

        Stopwatch taken = Stopwatch.StartNew();
        string written = KnownSecrets.Mask(words);

        // Under a second alone; without its bound on the work it takes minutes. A loaded machine has taken 13 s.
        Assert.True(taken.Elapsed < TimeSpan.FromSeconds(60), $"writing the log would take {taken.Elapsed}");
        Assert.EndsWith("left out)", written);
    }

    [Fact]
    public void A_sudo_password_is_known_from_the_start()
    {
        using SudoPassword typed = new("fake-Ibis-sudo");

        Assert.Equal(Hidden, KnownSecrets.Mask("fake-Ibis-sudo"));
    }

    [Fact]
    public async Task A_secret_saved_or_read_back_for_a_connection_is_known()
    {
        Connection connection = new(Guid.NewGuid(), "web", "example.invalid", 22, "ann", null);
        try
        {
            await Secrets.SaveAsync(connection, "fake-Ibis-saved", SecretPlace.Windows);
        }
        catch (CryptographicException)
        {
            // Off Windows nothing is saved there; it was given all the same.
        }
        Assert.Equal(Hidden, KnownSecrets.Mask("fake-Ibis-saved"));

        if (OperatingSystem.IsWindows())
        {
            // Kept by an earlier run: this one has only read it.
            byte[] kept = ProtectedData.Protect(Encoding.UTF8.GetBytes("fake-Ibis-revealed"), null, DataProtectionScope.CurrentUser);
            await Secrets.RevealAsync(connection with { Secret = Convert.ToBase64String(kept) });

            Assert.Equal(Hidden, KnownSecrets.Mask("fake-Ibis-revealed"));
        }
    }

    [Fact]
    public async Task Secrets_are_added_from_two_threads_while_another_text_is_masked()
    {
        KnownSecrets.Add("fake-Walrus-first");
        Task[] adding = [.. Enumerable.Range(0, 2).Select(thread => Task.Run(() =>
        {
            for (int i = 0; i < 100; i++)
            {
                KnownSecrets.Add($"fake-Narwhal-{thread}-{i}");
            }
        }))];
        while (!Task.WhenAll(adding).IsCompleted)
        {
            Assert.Equal($"the {Hidden}", KnownSecrets.Mask("the fake-Walrus-first"));
        }
        await Task.WhenAll(adding);

        Assert.Equal($"{Hidden} {Hidden}", KnownSecrets.Mask("fake-Narwhal-0-99 fake-Narwhal-1-0"));
    }
}

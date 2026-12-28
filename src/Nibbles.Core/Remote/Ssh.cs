using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.Programs;

namespace Nibbles.Core.Remote;

/// <summary>What ssh is asking for.</summary>
public enum PromptKind
{
    /// <summary>The password or passphrase saved for the connection.</summary>
    SavedSecret,

    /// <summary>Whether to trust a server not seen before.</summary>
    TrustHost,

    /// <summary>Anything else, which only the user can answer.</summary>
    Other,
}

public static class Ssh
{
    /// <summary>The ssh on the PATH, else Windows' own. <paramref name="folder"/> is the open one, which is never looked in
    /// (<see cref="ProgramPaths.Find"/>); <paramref name="path"/> stands for the PATH.</summary>
    public static string? Find(string? folder = null, string? path = null)
    {
        if (ProgramPaths.Find("ssh", folder, path) is { } found)
        {
            return found;
        }
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }
        string system = Path.Combine(Environment.SystemDirectory, "OpenSSH", "ssh.exe");
        return File.Exists(system) ? system : null;
    }

    /// <summary>The arguments that log in. No secret is ever among them.</summary>
    public static IReadOnlyList<string> Arguments(Connection connection)
    {
        List<string> arguments = ["-p", connection.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), "-l", connection.User,
            // A dropped network ends ssh in about 90 s, so a terminal that is gone is seen to be.
            "-o", "ServerAliveInterval=30"];
        arguments.AddRange(connection.KeyFile is { } key
            ? ["-i", key, "-o", "IdentitiesOnly=yes"]
            // Keys lying about would otherwise be tried first, and may ask for passphrases of their own.
            : ["-o", "PreferredAuthentications=password,keyboard-interactive"]);
        // After "--" the host cannot be taken for an option.
        arguments.AddRange(["--", connection.Host]);
        return arguments;
    }

    /// <summary>Tells apart what ssh asks. The saved secret goes only to the prompt it is for: a server words its own
    /// questions, which ssh marks with "(user@host) ", so none can pose as the key file's.</summary>
    public static PromptKind Classify(Connection connection, string prompt)
    {
        if (prompt.Contains("(yes/no", StringComparison.Ordinal) && !prompt.StartsWith('('))
        {
            return PromptKind.TrustHost;
        }
        if (connection.UsesKey)
        {
            return prompt.StartsWith("Enter passphrase for key ", StringComparison.Ordinal) ? PromptKind.SavedSecret : PromptKind.Other;
        }
        string who = $"{connection.User}@{connection.Host}";
        bool password = prompt.Equals($"{who}'s password: ", StringComparison.OrdinalIgnoreCase)
            || (prompt.StartsWith($"({who}) ", StringComparison.OrdinalIgnoreCase)
                && prompt[(who.Length + 3)..].Trim().Equals("Password:", StringComparison.OrdinalIgnoreCase));
        return password ? PromptKind.SavedSecret : PromptKind.Other;
    }

    /// <summary>Whether a keyboard-interactive prompt, as a server words it to the library's own login (no ssh process
    /// marks it), is the one the saved password answers: the password itself (<c>Password:</c>, <c>user's password:</c>,
    /// <c>(user@host) Password:</c>). A code, a new or an old password or anything else is the person's to answer, so the
    /// saved password goes to none of them.</summary>
    public static bool IsPasswordPrompt(string prompt)
    {
        string text = prompt.Trim();
        if (text.StartsWith('(') && text.IndexOf(") ", StringComparison.Ordinal) is var close and > 0)
        {
            text = text[(close + 2)..].TrimStart();
        }
        text = text.TrimEnd(':', ' ', '\t');
        const string Possessive = "'s password";
        return text.Equals("Password", StringComparison.OrdinalIgnoreCase)
            || (text.EndsWith(Possessive, StringComparison.OrdinalIgnoreCase)
                && text.Length > Possessive.Length
                && !text[..^Possessive.Length].Any(char.IsWhiteSpace));
    }
}

/// <summary>
/// Answers the questions of one ssh, which runs a helper program to ask them (SSH_ASKPASS). The helper is this app
/// again; it reaches the window over a pipe only this Windows user can open, and proves it was started for this
/// connection with a token.
/// </summary>
public sealed class AskPass : IDisposable
{
    public const string PipeVariable = "NIBBLES_ASKPASS_PIPE";
    public const string TokenVariable = "NIBBLES_ASKPASS_TOKEN";

    private readonly string pipe = $"nibbles-askpass-{Guid.NewGuid():N}";
    private readonly string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private readonly CancellationTokenSource closing = new();
    private readonly Func<string, Task<string?>> answer;

    /// <param name="answer">Given ssh's question, what to say, or null to refuse.</param>
    public AskPass(Func<string, Task<string?>> answer)
    {
        this.answer = answer;
        // The first instance is made before ssh starts, so that the helper always finds one.
        _ = ServeAsync(Listen());
    }

    /// <summary>What the ssh process is started with.</summary>
    public Dictionary<string, string> Variables(string helper) => new()
    {
        ["SSH_ASKPASS"] = helper,
        ["SSH_ASKPASS_REQUIRE"] = "force",
        [PipeVariable] = pipe,
        [TokenVariable] = token,
    };

    /// <summary>The helper's side: takes the question to the window and prints what it says. Returns the exit code.</summary>
    public static int Ask(string pipeName, string tokenValue, string prompt, TextWriter output)
    {
        try
        {
            using NamedPipeClientStream client = new(".", pipeName, PipeDirection.InOut, PipeOptions.CurrentUserOnly);
            client.Connect(5000);
            using StreamWriter writer = new(client, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
            using StreamReader reader = new(client, Encoding.UTF8, leaveOpen: true);
            writer.WriteLine(tokenValue);
            writer.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(prompt)));
            if (reader.ReadLine() is not { Length: > 0 } reply || reply[0] != '=')
            {
                return 1;
            }
            output.Write(Encoding.UTF8.GetString(Convert.FromBase64String(reply[1..])) + "\n");
            output.Flush();
            return 0;
        }
        catch (Exception failed) when (failed is IOException or TimeoutException or UnauthorizedAccessException or FormatException)
        {
            return 1;
        }
    }

    public void Dispose() => closing.Cancel();

    private NamedPipeServerStream Listen() => new(pipe, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
        PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    private async Task ServeAsync(NamedPipeServerStream server)
    {
        while (!closing.IsCancellationRequested)
        {
            try
            {
                using (server)
                {
                    await server.WaitForConnectionAsync(closing.Token);
                    using StreamReader reader = new(server, Encoding.UTF8, leaveOpen: true);
                    using StreamWriter writer = new(server, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
                    string? given = await reader.ReadLineAsync(closing.Token);
                    string? asked = await reader.ReadLineAsync(closing.Token);
                    if (given is not null && asked is not null
                        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(token)))
                    {
                        string? said = await answer(Encoding.UTF8.GetString(Convert.FromBase64String(asked)));
                        await writer.WriteLineAsync(said is null ? "-" : "=" + Convert.ToBase64String(Encoding.UTF8.GetBytes(said)));
                        if (OperatingSystem.IsWindows())
                        {
                            server.WaitForPipeDrain();
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception failed) when (failed is IOException or FormatException or ObjectDisposedException)
            {
                // The helper went away; the next question gets a new pipe.
            }
            server = Listen();
        }
        server.Dispose();
    }
}

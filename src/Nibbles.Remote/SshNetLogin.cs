using Nibbles.Core.Remote;
using Renci.SshNet;
using Renci.SshNet.Common;
using Renci.SshNet.Security;

namespace Nibbles.Remote;

/// <summary>
/// How a login is made over SSH.NET, for the SFTP link and the command login alike: one way to log in, one host-key check, and
/// the secret forgotten once the connect is over. It is used on SSH.NET's shared <see cref="BaseClient"/>, and never sets up the
/// library's logging, so no secret can reach one.
/// </summary>
internal sealed class SshNetLogin
{
    /// <summary>What checks the host's key, for the login and for any later key exchange: the login without its secret, which
    /// is not held past the connect (a Reconnect asks for the login again).</summary>
    private RemoteLogin? hostCheck;
    private RemoteFailure? hostRefused;

    /// <summary>Why the host's key was refused, where it was: it is what the failed connect means.</summary>
    public RemoteFailure? HostRefused => hostRefused;

    /// <summary>The connection's details with its login methods and the key types already on file asked for first. The
    /// <paramref name="forget"/> it gives lets go of the secret, and is called when the connect is over, done or not.</summary>
    public ConnectionInfo Prepare(RemoteLogin asked, out Action forget)
    {
        hostCheck = asked with { Secret = null };
        Connection who = asked.Connection;
        ConnectionInfo info = new(who.Host, who.Port, who.User, Methods(asked, out forget));
        PreferKnownKeys(info, asked.KnownHosts.TypesFor(who.Host, who.Port));
        return info;
    }

    /// <summary>Has the client's host key checked against the known hosts, as <c>ssh</c> does.</summary>
    public void Watch(BaseClient client) => client.HostKeyReceived += OnHostKey;

    public void Unwatch(BaseClient client) => client.HostKeyReceived -= OnHostKey;

    /// <summary>What a failed connect means: the refusal of the host's key where there was one.</summary>
    public RemoteFailure Translate(Exception failed) => hostRefused ?? TranslateConnect(failed);

    private static AuthenticationMethod[] Methods(RemoteLogin asked, out Action forget)
    {
        Connection who = asked.Connection;
        forget = () => { };
        if (who.KeyFile is { } keyPath)
        {
            return [new PrivateKeyAuthenticationMethod(who.User, OpenKey(asked, keyPath))];
        }
        string? secret = asked.Secret ?? asked.Ask($"{who.User}@{who.Host}'s password: ").GetAwaiter().GetResult();
        if (secret is null)
        {
            throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
        }
        // The saved secret goes to one prompt, once, as the terminal's AskPass sends it: a wrong password is not sent again
        // by the second method.
        Answers answers = new(asked, secret);
        KeyboardInteractiveAuthenticationMethod interactive = new(who.User);
        interactive.AuthenticationPrompt += answers.OnPrompt;
        Forgetting password = new(new CountedPassword(who.User, secret, answers));
        forget = () =>
        {
            answers.Forget();
            password.Forget();
        };
        return [password, interactive];
    }

    private static PrivateKeyFile OpenKey(RemoteLogin asked, string keyPath)
    {
        string? passphrase = asked.Secret;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return passphrase is null ? new PrivateKeyFile(keyPath) : new PrivateKeyFile(keyPath, passphrase);
            }
            catch (SshPassPhraseNullOrEmptyException) when (attempt == 1)
            {
                passphrase = asked.Ask($"Enter passphrase for key '{keyPath}': ").GetAwaiter().GetResult()
                    ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
            }
            catch (SshException failed) when (failed is not SshPassPhraseNullOrEmptyException)
            {
                throw new RemoteFailure(RemoteFailureKind.Refused, $"The key file {keyPath} cannot be used: {failed.Message}", failed);
            }
        }
    }

    /// <summary>Asks the server for the key types already on file first, so a known server is checked against the key held
    /// for it, as ssh does; the others follow, for a server not known.</summary>
    private static void PreferKnownKeys(ConnectionInfo info, IReadOnlyList<string> known)
    {
        if (known.Count == 0)
        {
            return;
        }
        List<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> all = [.. info.HostKeyAlgorithms];
        IEnumerable<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> first = all
            .Where(algorithm => known.Contains(KeyType(algorithm.Key), StringComparer.Ordinal));
        List<KeyValuePair<string, Func<byte[], KeyHostAlgorithm>>> ordered = [.. first, .. all.Except(first)];
        info.HostKeyAlgorithms.Clear();
        foreach (KeyValuePair<string, Func<byte[], KeyHostAlgorithm>> algorithm in ordered)
        {
            info.HostKeyAlgorithms[algorithm.Key] = algorithm.Value;
        }
    }

    /// <summary>The key type a known hosts line names: the RSA signature variants all hold an <c>ssh-rsa</c> key.</summary>
    private static string KeyType(string algorithm) => algorithm.StartsWith("rsa-sha2-", StringComparison.Ordinal) ? "ssh-rsa" : algorithm;

    private void OnHostKey(object? sender, HostKeyEventArgs key)
    {
        if (hostCheck is not { } asked)
        {
            key.CanTrust = false;
            return;
        }
        try
        {
            // On the library's own thread, which may wait for the person's answer.
            asked.AcceptHostAsync(KeyType(key.HostKeyName), key.HostKey).GetAwaiter().GetResult();
            key.CanTrust = true;
        }
        catch (RemoteFailure refused)
        {
            hostRefused = refused;
            key.CanTrust = false;
        }
    }

    private static RemoteFailure TranslateConnect(Exception failed) => failed switch
    {
        RemoteFailure already => already,
        SshAuthenticationException => new RemoteFailure(RemoteFailureKind.Refused, failed.Message, failed),
        SshPassPhraseNullOrEmptyException => new RemoteFailure(RemoteFailureKind.Refused, failed.Message, failed),
        SshException when failed.Message.Contains("ubsystem", StringComparison.Ordinal) =>
            new RemoteFailure(RemoteFailureKind.NoSftp, "This server does not offer SFTP", failed),
        _ => new RemoteFailure(RemoteFailureKind.Unreachable, failed.Message, failed),
    };

    /// <summary>The saved secret, whether it has gone to a prompt yet, and the answers to a keyboard-interactive login.</summary>
    private sealed class Answers
    {
        private RemoteLogin? login;
        private string? saved;
        private int taken;

        public Answers(RemoteLogin asked, string secret)
        {
            login = asked;
            saved = secret;
        }

        public bool Take() => Interlocked.Exchange(ref taken, 1) == 0;

        /// <summary>Lets go of the login and its secret once the login is over.</summary>
        public void Forget()
        {
            login = null;
            saved = null;
        }

        public void OnPrompt(object? sender, AuthenticationPromptEventArgs prompts)
        {
            RemoteLogin asked = login ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login is over.");
            foreach (AuthenticationPrompt prompt in prompts.Prompts)
            {
                // The saved password goes only to a prompt for the password, and only the first time; anything else (a code)
                // is the person's to answer.
                prompt.Response = Ssh.IsPasswordPrompt(prompt.Request) && Take() && saved is { } password
                    ? password
                    : asked.Ask(prompt.Request).GetAwaiter().GetResult() ?? string.Empty;
            }
        }
    }

    /// <summary>Holds a login method only while the login lasts: the library keeps the method, and the password it was made
    /// with, as long as the connection.</summary>
    private sealed class Forgetting(AuthenticationMethod inner) : AuthenticationMethod(inner.Username)
    {
        private AuthenticationMethod? held = inner;

        public override string Name { get; } = inner.Name;

        public override AuthenticationResult Authenticate(Session session) =>
            (held ?? throw new RemoteFailure(RemoteFailureKind.Refused, "The login is over.")).Authenticate(session);

        public void Forget() => held = null;
    }

    /// <summary>The password method, which marks the secret as sent when it tries it, so keyboard-interactive does not send
    /// it again.</summary>
    private sealed class CountedPassword(string user, string secret, Answers answers) : PasswordAuthenticationMethod(user, secret)
    {
        public override AuthenticationResult Authenticate(Session session)
        {
            answers.Take();
            return base.Authenticate(session);
        }
    }
}

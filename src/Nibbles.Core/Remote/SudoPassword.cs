using System.Security.Cryptography;
using System.Text;
using Nibbles.Core.State;

namespace Nibbles.Core.Remote;

/// <summary>
/// The password typed for sudo, held as bytes in memory only and wiped when it is let go. It is never written, never put in a
/// command line, a log or an exception: its text is "(hidden)", and its bytes leave only through <see cref="Input"/>, which
/// <see cref="SudoSave"/> alone calls (a rule test holds that).
/// </summary>
public sealed class SudoPassword : IDisposable
{
    private readonly byte[] bytes;
    private bool disposed;

    public SudoPassword(string typed)
    {
        KnownSecrets.Add(typed);
        bytes = Encoding.UTF8.GetBytes(typed);
    }

    /// <summary>Whether it has been wiped.</summary>
    public bool IsWiped => disposed;

    /// <summary>What sudo's standard input is given: the bytes and one line break. The caller wipes the array after it is sent.</summary>
    internal byte[] Input()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        byte[] input = new byte[bytes.Length + 1];
        bytes.CopyTo(input, 0);
        input[^1] = (byte)'\n';
        return input;
    }

    public override string ToString() => "(hidden)";

    public void Dispose()
    {
        disposed = true;
        CryptographicOperations.ZeroMemory(bytes);
    }
}

/// <summary>What a server's session remembers of sudo: whether it needs no password (asked once, with <c>sudo -n</c>), and the
/// password the person typed. Both live as long as the session; a wrong password, and the session's close, wipe the password.
/// A drop and Reconnect keep them.</summary>
public sealed class SudoState
{
    private readonly Lock sync = new();
    private SudoPassword? password;

    /// <summary>True where <c>sudo -n</c> worked (no password is asked), false where it said one is needed, null where it has not
    /// been tried.</summary>
    public bool? NoPassword { get; set; }

    /// <summary>Whether a password is held.</summary>
    public bool HasPassword
    {
        get
        {
            lock (sync)
            {
                return password is not null;
            }
        }
    }

    internal SudoPassword? Password
    {
        get
        {
            lock (sync)
            {
                return password;
            }
        }
    }

    public void Hold(SudoPassword typed)
    {
        SudoPassword? old;
        lock (sync)
        {
            old = password;
            password = typed;
        }
        if (!ReferenceEquals(old, typed))
        {
            old?.Dispose();
        }
    }

    /// <summary>Wipes the password. What is known of whether none is needed stays.</summary>
    public void Forget()
    {
        SudoPassword? old;
        lock (sync)
        {
            old = password;
            password = null;
        }
        old?.Dispose();
    }

    /// <summary>Wipes the password and what is known of the server: the session is closing.</summary>
    public void Clear()
    {
        Forget();
        NoPassword = null;
    }
}

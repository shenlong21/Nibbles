using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nibbles.Core.Files;
using Nibbles.Core.State;

namespace Nibbles.Core.Remote;

/// <summary>Where a connection's saved secret is kept.</summary>
public enum SecretPlace
{
    /// <summary>Encrypted by Windows for this user (DPAPI), in the connections file.</summary>
    Windows,

    /// <summary>In the system's keyring, encrypted by it.</summary>
    Keyring,

    /// <summary>Unencrypted, in a file only this user can read: where there is no keyring, and only if the user agrees.</summary>
    File,
}

/// <summary>
/// Saves, reads and forgets a connection's secret. On Windows, Windows encrypts it; elsewhere the system's keyring keeps it,
/// and where none is running, a file only the user can read. What a connection keeps (<see cref="Connection.Secret"/>) is
/// Windows' encrypted text, or a mark that says which of the other two holds it.
/// </summary>
public static class Secrets
{
    private const string KeyringMark = "keyring:";
    private const string FileMark = "file:";

    /// <summary>The file a secret is kept in unencrypted.</summary>
    public static SecretFile File { get; } = new(DataFolder.Of("secrets.json"));

    /// <summary>Where a new secret would be kept here.</summary>
    public static async Task<SecretPlace> PlaceAsync()
    {
        if (OperatingSystem.IsWindows())
        {
            return SecretPlace.Windows;
        }
        using Keyring? keyring = await Keyring.OpenAsync();
        return keyring is null ? SecretPlace.File : SecretPlace.Keyring;
    }

    /// <summary>Where a saved secret is.</summary>
    public static SecretPlace PlaceOf(string saved) =>
        saved == KeyringMark ? SecretPlace.Keyring : saved == FileMark ? SecretPlace.File : SecretPlace.Windows;

    /// <summary>Whether a saved secret can be read here: Windows' only on Windows.</summary>
    public static bool Readable(string saved) => PlaceOf(saved) != SecretPlace.Windows || OperatingSystem.IsWindows();

    /// <summary>Saves a connection's secret where <paramref name="place"/> says; returns what the connection keeps.</summary>
    /// <exception cref="CryptographicException">It could not be saved; the message says why.</exception>
    public static async Task<string> SaveAsync(Connection connection, string secret, SecretPlace place)
    {
        KnownSecrets.Add(secret);
        switch (place)
        {
            case SecretPlace.Windows when OperatingSystem.IsWindows():
                return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser));
            case SecretPlace.Keyring:
                await WithKeyringAsync(keyring => keyring.StoreAsync(connection.Id, $"Nibbles: {connection.Address}", secret));
                return KeyringMark;
            case SecretPlace.File:
                Guard(() => File.Write(connection.Id, secret));
                return FileMark;
            default:
                throw new CryptographicException("Only Windows can encrypt a secret with Windows' encryption.");
        }
    }

    /// <summary>A connection's saved secret.</summary>
    /// <exception cref="CryptographicException">It cannot be read; the message says why.</exception>
    public static async Task<string> RevealAsync(Connection connection)
    {
        string secret = await ReadSavedAsync(connection);
        KnownSecrets.Add(secret);
        return secret;
    }

    private static async Task<string> ReadSavedAsync(Connection connection)
    {
        string saved = connection.Secret ?? throw new CryptographicException("No secret is saved.");
        switch (PlaceOf(saved))
        {
            case SecretPlace.Keyring:
                string? kept = null;
                await WithKeyringAsync(async keyring => kept = await keyring.ReadAsync(connection.Id));
                return kept ?? throw new CryptographicException("The saved password is no longer in the keyring.");
            case SecretPlace.File:
                string? written = null;
                Guard(() => written = File.Read(connection.Id));
                return written ?? throw new CryptographicException($"The saved password is no longer in {File.Path}.");
            default:
                if (!OperatingSystem.IsWindows())
                {
                    throw new CryptographicException("The password was saved on Windows, which alone can read it.");
                }
                try
                {
                    return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved), null, DataProtectionScope.CurrentUser));
                }
                catch (Exception failed) when (failed is CryptographicException or FormatException)
                {
                    throw new CryptographicException("The saved password cannot be read: it was saved by another Windows user or on another computer.", failed);
                }
        }
    }

    /// <summary>Removes a secret from where it was kept (Windows' lives only in the connection, which drops it).</summary>
    /// <exception cref="CryptographicException">It could not be removed; the message says why.</exception>
    public static async Task ForgetAsync(Guid id, string saved)
    {
        switch (PlaceOf(saved))
        {
            case SecretPlace.Keyring:
                await WithKeyringAsync(keyring => keyring.DeleteAsync(id));
                break;
            case SecretPlace.File:
                Guard(() => File.Remove(id));
                break;
        }
    }

    private static async Task WithKeyringAsync(Func<Keyring, Task> use)
    {
        using Keyring keyring = await Keyring.OpenAsync() ?? throw new CryptographicException("No keyring is running.");
        try
        {
            await use(keyring);
        }
        catch (Exception failed) when (failed is Tmds.DBus.Protocol.DBusExceptionBase or TimeoutException or IOException)
        {
            throw new CryptographicException($"The keyring did not answer: {failed.Message}", failed);
        }
    }

    private static void Guard(Action use)
    {
        try
        {
            use();
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            throw new CryptographicException(failed.Message, failed);
        }
    }
}

/// <summary>Secrets kept unencrypted in one file, by connection, that only its owner can read or write (0600). Used only
/// where no keyring is running, and only once the user has agreed.</summary>
public sealed class SecretFile(string path)
{
    public string Path { get; } = path;

    /// <summary>The connection's secret, or null.</summary>
    /// <exception cref="IOException">The file is there but cannot be read.</exception>
    public string? Read(Guid id) => ReadAll().GetValueOrDefault(id.ToString("D"));

    public void Write(Guid id, string secret)
    {
        Dictionary<string, string> all = ReadAll();
        all[id.ToString("D")] = secret;
        Save(all);
    }

    public void Remove(Guid id)
    {
        Dictionary<string, string> all = ReadAll();
        if (all.Remove(id.ToString("D")))
        {
            Save(all);
        }
    }

    private Dictionary<string, string> ReadAll()
    {
        if (!System.IO.File.Exists(Path))
        {
            return [];
        }
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(Path)) ?? [];
        }
        catch (JsonException failed)
        {
            throw new IOException($"The saved passwords could not be read: {Path}", failed);
        }
    }

    private void Save(Dictionary<string, string> all)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        AtomicFile.Write(Path, Encoding.UTF8.GetBytes(JsonSerializer.Serialize(all)), ownerOnly: true);
    }
}

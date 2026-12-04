using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nibbles.Core.Files;

namespace Nibbles.Core.Remote;

/// <summary>A server to log in to. <see cref="Secret"/> is the password, or the key file's passphrase, as Windows
/// encrypted it for this user; null where there is none.</summary>
public sealed record Connection(
    Guid Id,
    string Name,
    string Host,
    int Port,
    string User,
    string? KeyFile = null,
    string? Secret = null)
{
    [JsonIgnore]
    public bool UsesKey => KeyFile is not null;

    /// <summary>Whether a saved secret can be used here: only Windows saves them (one copied from it elsewhere is not).</summary>
    [JsonIgnore]
    public bool HasSavedSecret => Secret is not null && Secrets.CanSave;

    [JsonIgnore]
    public string Address => Port == 22 ? $"{User}@{Host}" : $"{User}@{Host}:{Port}";

    /// <summary>Why the connection cannot be used, or null. A host or user that began like an option, or held a space,
    /// would be read by ssh as something other than a name.</summary>
    public string? Problem()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return "Give the connection a name.";
        }
        if (!IsName(Host))
        {
            return "Enter a host name or IP address, without spaces.";
        }
        if (!IsName(User))
        {
            return "Enter a username, without spaces.";
        }
        if (Port is < 1 or > 65535)
        {
            return "The port is a number from 1 to 65535.";
        }
        return KeyFile is not null && !File.Exists(KeyFile) ? "The key file is not there." : null;
    }

    private static bool IsName(string value) =>
        value.Length > 0 && value[0] != '-' && !value.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c is '"' or '\'');
}

/// <summary>Windows' own encryption, which only the same Windows user can undo.</summary>
public static class Secrets
{
    /// <summary>Whether secrets can be saved: Windows alone has the encryption they are kept with. Elsewhere ssh asks
    /// each time.</summary>
    public static bool CanSave => OperatingSystem.IsWindows();

    public static string Protect(string secret) => OperatingSystem.IsWindows()
        ? Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), null, DataProtectionScope.CurrentUser))
        : throw new PlatformNotSupportedException("Saving passwords needs Windows.");

    /// <exception cref="CryptographicException">Saved by another user or on another computer.</exception>
    public static string Reveal(string saved)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Saved passwords need Windows.");
        }
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(saved), null, DataProtectionScope.CurrentUser));
        }
        catch (FormatException failed)
        {
            throw new CryptographicException("The saved password is damaged.", failed);
        }
    }
}

/// <summary>The saved connections, kept per folder in the user's own profile, never in the folder.</summary>
public sealed class ConnectionStore(string path)
{
    public IReadOnlyList<Connection> For(string folder) => Read().GetValueOrDefault(Key(folder)) ?? [];

    public void Save(string folder, Connection connection)
    {
        Dictionary<string, List<Connection>> all = Read();
        List<Connection> list = all.GetValueOrDefault(Key(folder)) ?? [];
        int at = list.FindIndex(saved => saved.Id == connection.Id);
        if (at < 0)
        {
            list.Add(connection);
        }
        else
        {
            list[at] = connection;
        }
        all[Key(folder)] = list;
        Write(all);
    }

    public void Delete(string folder, Guid id)
    {
        Dictionary<string, List<Connection>> all = Read();
        if (all.TryGetValue(Key(folder), out List<Connection>? list))
        {
            list.RemoveAll(saved => saved.Id == id);
            Write(all);
        }
    }

    /// <summary>A file that is there but cannot be read is an error, so that it is never written over with nothing.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    private Dictionary<string, List<Connection>> Read()
    {
        if (!File.Exists(path))
        {
            return [];
        }
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, List<Connection>>>(File.ReadAllText(path)) ?? [];
        }
        catch (JsonException failed)
        {
            throw new IOException($"The saved connections could not be read: {path}", failed);
        }
    }

    private void Write(Dictionary<string, List<Connection>> all)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        AtomicFile.Write(path, JsonSerializer.Serialize(all));
    }

    private static string Key(string folder) => Paths.Key(folder);
}

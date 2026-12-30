using System.Text.Json;
using System.Text.Json.Serialization;
using Nibbles.Core.Files;

namespace Nibbles.Core.Remote;

/// <summary>A server to log in to. <see cref="Secret"/> says where its password, or its key file's passphrase, is kept
/// (<see cref="Secrets"/>): encrypted by Windows, or a mark for the keyring or the owner-only file; null where none is.
/// <see cref="RunsUnasked"/> is the person's choice not to be asked before a script runs on it; a connection saved
/// without it asks.</summary>
public sealed record Connection(
    Guid Id,
    string Name,
    string Host,
    int Port,
    string User,
    string? KeyFile = null,
    string? Secret = null,
    bool RunsUnasked = false)
{
    [JsonIgnore]
    public bool UsesKey => KeyFile is not null;

    /// <summary>Whether a saved secret can be used here: one Windows encrypted is read only on Windows.</summary>
    [JsonIgnore]
    public bool HasSavedSecret => Secret is not null && Secrets.Readable(Secret);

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

/// <summary>The saved connections, kept per folder in the user's own profile, never in the folder. A window with no folder
/// (a null one here) has a list of its own.</summary>
/// <param name="path">The file.</param>
/// <param name="readOnly">The file is only ever read: <see cref="Save"/> and <see cref="Delete"/> write nothing.</param>
public sealed class ConnectionStore(string path, bool readOnly = false)
{
    /// <summary>Raised after a connection has been saved or deleted and the file written.</summary>
    public event Action? Changed;

    public IReadOnlyList<Connection> For(string? folder) => Read().GetValueOrDefault(Key(folder)) ?? [];

    public void Save(string? folder, Connection connection)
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

    public void Delete(string? folder, Guid id)
    {
        Dictionary<string, List<Connection>> all = Read();
        if (all.TryGetValue(Key(folder), out List<Connection>? list))
        {
            list.RemoveAll(saved => saved.Id == id);
            Write(all);
        }
    }

    /// <summary>Writes a change to a connection into whichever list holds one of its id: a page opened from it may be in a
    /// window that has since been given a folder, whose list is another. False, with nothing written, where no list
    /// does.</summary>
    public bool Update(Connection connection)
    {
        Dictionary<string, List<Connection>> all = Read();
        foreach (List<Connection> list in all.Values)
        {
            int at = list.FindIndex(saved => saved.Id == connection.Id);
            if (at >= 0)
            {
                list[at] = connection;
                Write(all);
                return true;
            }
        }
        return false;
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
        if (readOnly)
        {
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        AtomicFile.Write(path, JsonSerializer.Serialize(all));
        Changed?.Invoke();
    }

    // The empty key is the window with no folder's: a folder's is its full path, which is never empty.
    private static string Key(string? folder) => folder is null ? string.Empty : Paths.Key(folder);
}

using System.Security.Cryptography;
using System.Text;
using Tmds.DBus.Protocol;

namespace Nibbles.Core.Remote;

/// <summary>
/// The system's keyring (GNOME Keyring, KWallet, KeePassXC), reached over D-Bus by freedesktop's Secret Service API. A
/// connection's secret is one item in the default collection, found by the connection's id. The keyring encrypts it and
/// unlocks with the user's login; where it is locked, it asks the user itself.
/// </summary>
internal sealed class Keyring : IDisposable
{
    private const string Service = "org.freedesktop.secrets";
    private const string ServicePath = "/org/freedesktop/secrets";
    private const string ServiceInterface = "org.freedesktop.Secret.Service";
    private const string CollectionInterface = "org.freedesktop.Secret.Collection";
    private const string ItemInterface = "org.freedesktop.Secret.Item";
    private const string PromptInterface = "org.freedesktop.Secret.Prompt";

    /// <summary>The Secret Service's "no object": no prompt is needed, or no collection is there.</summary>
    private const string Nothing = "/";

    /// <summary>How long the keyring has to answer a call.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    /// <summary>How long the user has to answer the keyring's own prompt (its password, to unlock it).</summary>
    private static readonly TimeSpan PromptPatience = TimeSpan.FromMinutes(5);

    private readonly DBusConnection bus;

    /// <summary>The session secrets travel in: "plain", as the session bus is the user's own.</summary>
    private string session = Nothing;

    private Keyring(DBusConnection bus) => this.bus = bus;

    private delegate void Body(ref MessageWriter writer);

    /// <summary>The keyring, or null where none answers: no session bus, no keyring running, or one with no default
    /// collection to keep secrets in.</summary>
    public static async Task<Keyring?> OpenAsync()
    {
        if (OperatingSystem.IsWindows() || DBusAddress.Session is not { Length: > 0 } address)
        {
            return null;
        }
        Keyring keyring = new(new DBusConnection(address));
        try
        {
            await keyring.bus.ConnectAsync().AsTask().WaitAsync(Patience);
            keyring.session = await keyring.CallAsync(ServicePath, ServiceInterface, "OpenSession", "sv",
                (ref MessageWriter writer) =>
                {
                    writer.WriteString("plain");
                    writer.WriteVariantString(string.Empty);
                },
                (message, _) =>
                {
                    Reader reader = message.GetBodyReader();
                    reader.ReadVariantValue();
                    return reader.ReadObjectPathAsString();
                });
            if (await keyring.DefaultCollectionAsync() is not null)
            {
                return keyring;
            }
        }
        catch (Exception failed) when (failed is DBusExceptionBase or TimeoutException or IOException)
        {
            // No keyring here.
        }
        keyring.Dispose();
        return null;
    }

    /// <summary>Keeps a secret for a connection, in place of one kept before.</summary>
    /// <exception cref="CryptographicException">The keyring refused, or the user did not unlock it.</exception>
    public async Task StoreAsync(Guid id, string label, string secret)
    {
        string collection = await DefaultCollectionAsync() ?? throw new CryptographicException("The keyring has no default collection.");
        await UnlockAsync([collection]);
        byte[] value = Encoding.UTF8.GetBytes(secret);
        try
        {
            string prompt = await CallAsync(collection, CollectionInterface, "CreateItem", "a{sv}(oayays)b",
                (ref MessageWriter writer) =>
                {
                    ArrayStart properties = writer.WriteDictionaryStart();
                    writer.WriteDictionaryEntryStart();
                    writer.WriteString("org.freedesktop.Secret.Item.Label");
                    writer.WriteVariantString(label);
                    writer.WriteDictionaryEntryStart();
                    writer.WriteString("org.freedesktop.Secret.Item.Attributes");
                    writer.WriteVariant(new Dict<string, string>(Attributes(id)).AsVariantValue());
                    writer.WriteDictionaryEnd(properties);
                    WriteSecret(ref writer, value);
                    // Replaces the item with the same attributes: the connection's earlier secret.
                    writer.WriteBool(true);
                },
                (message, _) =>
                {
                    Reader reader = message.GetBodyReader();
                    reader.ReadObjectPathAsString();
                    return reader.ReadObjectPathAsString();
                });
            await PromptAsync(prompt);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(value);
        }
    }

    /// <summary>A connection's secret, or null where the keyring holds none for it.</summary>
    /// <exception cref="CryptographicException">The user did not unlock the keyring.</exception>
    public async Task<string?> ReadAsync(Guid id)
    {
        if (await FindAsync(id) is not [var item, ..])
        {
            return null;
        }
        byte[] value = await CallAsync(item, ItemInterface, "GetSecret", "o",
            (ref MessageWriter writer) => writer.WriteObjectPath(session),
            (message, _) =>
            {
                // (oayays): the session, the parameters (none for "plain"), the value, its content type.
                Reader reader = message.GetBodyReader();
                reader.AlignStruct();
                reader.ReadObjectPathAsString();
                reader.ReadArrayOfByte();
                return reader.ReadArrayOfByte();
            });
        try
        {
            return Encoding.UTF8.GetString(value);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(value);
        }
    }

    /// <summary>Removes a connection's secret, where there is one.</summary>
    public async Task DeleteAsync(Guid id)
    {
        foreach (string item in await FindAsync(id))
        {
            await PromptAsync(await CallAsync(item, ItemInterface, "Delete", null, null, ReadPath));
        }
    }

    public void Dispose() => bus.Dispose();

    /// <summary>What finds a connection's item, and tells it from any other program's.</summary>
    private static Dictionary<string, string> Attributes(Guid id) => new()
    {
        ["application"] = "nibbles",
        ["nibbles-connection"] = id.ToString("D"),
    };

    private static string ReadPath(Message message, object? state) => message.GetBodyReader().ReadObjectPathAsString();

    private static List<string> ReadPaths(ref Reader reader)
    {
        List<string> paths = [];
        ArrayEnd end = reader.ReadArrayStart(DBusType.ObjectPath);
        while (reader.HasNext(end))
        {
            paths.Add(reader.ReadObjectPathAsString());
        }
        return paths;
    }

    private async Task<string?> DefaultCollectionAsync()
    {
        string path = await CallAsync(ServicePath, ServiceInterface, "ReadAlias", "s",
            (ref MessageWriter writer) => writer.WriteString("default"), ReadPath);
        return path == Nothing ? null : path;
    }

    /// <summary>The connection's items, unlocked.</summary>
    private async Task<List<string>> FindAsync(Guid id)
    {
        (List<string> unlocked, List<string> locked) = await CallAsync(ServicePath, ServiceInterface, "SearchItems", "a{ss}",
            (ref MessageWriter writer) =>
            {
                ArrayStart attributes = writer.WriteDictionaryStart();
                foreach ((string key, string value) in Attributes(id))
                {
                    writer.WriteDictionaryEntryStart();
                    writer.WriteString(key);
                    writer.WriteString(value);
                }
                writer.WriteDictionaryEnd(attributes);
            },
            (message, _) =>
            {
                Reader reader = message.GetBodyReader();
                return (ReadPaths(ref reader), ReadPaths(ref reader));
            });
        if (locked.Count > 0)
        {
            await UnlockAsync(locked);
        }
        return [.. unlocked, .. locked];
    }

    private async Task UnlockAsync(IReadOnlyList<string> paths)
    {
        string prompt = await CallAsync(ServicePath, ServiceInterface, "Unlock", "ao",
            (ref MessageWriter writer) =>
            {
                ArrayStart objects = writer.WriteArrayStart(DBusType.ObjectPath);
                foreach (string path in paths)
                {
                    writer.WriteObjectPath(path);
                }
                writer.WriteArrayEnd(objects);
            },
            (message, _) =>
            {
                Reader reader = message.GetBodyReader();
                ReadPaths(ref reader);
                return reader.ReadObjectPathAsString();
            });
        await PromptAsync(prompt);
    }

    /// <summary>Shows the keyring's own prompt, where it asks for one, and waits for the user's answer.</summary>
    private async Task PromptAsync(string prompt)
    {
        if (prompt == Nothing)
        {
            return;
        }
        TaskCompletionSource<bool> answered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        MatchRule completed = new() { Type = MessageType.Signal, Interface = PromptInterface, Member = "Completed", Path = prompt };
        using IDisposable watching = await bus.AddMatchAsync(completed,
            (message, _) => message.GetBodyReader().ReadBool(),
            (Notification<bool> notification) =>
            {
                if (notification.HasValue)
                {
                    answered.TrySetResult(notification.Value);
                }
                else if (notification.Exception is { } failed)
                {
                    answered.TrySetException(failed);
                }
            },
            false, ObserverFlags.None, null);
        // Watched before it is shown, so that a quick answer is not missed.
        await CallAsync(prompt, PromptInterface, "Prompt", "s", (ref MessageWriter writer) => writer.WriteString(string.Empty), (_, _) => true);
        if (await answered.Task.WaitAsync(PromptPatience))
        {
            throw new CryptographicException("The keyring was not unlocked.");
        }
    }

    private void WriteSecret(ref MessageWriter writer, byte[] value)
    {
        writer.WriteStructureStart();
        writer.WriteObjectPath(session);
        writer.WriteArray(Array.Empty<byte>());
        writer.WriteArray(value);
        writer.WriteString("text/plain; charset=utf8");
    }

    private Task<T> CallAsync<T>(string path, string @interface, string member, string? signature, Body? body, MessageValueReader<T> read)
    {
        MessageWriter writer = bus.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, path, @interface, member, signature, MessageFlags.None);
            body?.Invoke(ref writer);
            return bus.CallMethodAsync(writer.CreateMessage(), read, null).WaitAsync(Patience);
        }
        finally
        {
            writer.Dispose();
        }
    }
}

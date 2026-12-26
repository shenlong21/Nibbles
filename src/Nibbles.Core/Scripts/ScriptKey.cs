using Nibbles.Core.Files;

namespace Nibbles.Core.Scripts;

/// <summary>Which script something is kept for: a local file, compared as this system compares paths, or a file on a server
/// (a connection's id and its path), compared exactly. A local key and a server's are never equal.</summary>
public sealed class ScriptKey : IEquatable<ScriptKey>
{
    private ScriptKey(Guid? connection, string path)
    {
        Connection = connection;
        Path = path;
    }

    /// <summary>The server's connection; null for a local file.</summary>
    public Guid? Connection { get; }

    /// <summary>A local file's full path, or the path on the server as given.</summary>
    public string Path { get; }

    public static ScriptKey Local(string path) => new(null, System.IO.Path.GetFullPath(path));

    public static ScriptKey OnServer(Guid connection, string path) => new(connection, path);

    public bool Equals(ScriptKey? other) => other is not null && Connection == other.Connection
        && (Connection is null ? Paths.Same(Path, other.Path) : string.Equals(Path, other.Path, StringComparison.Ordinal));

    public override bool Equals(object? obj) => Equals(obj as ScriptKey);

    public override int GetHashCode() =>
        HashCode.Combine(Connection, (Connection is null ? Paths.Comparer : StringComparer.Ordinal).GetHashCode(Path));
}

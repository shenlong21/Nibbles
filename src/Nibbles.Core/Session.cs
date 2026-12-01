using System.Text.Json;

namespace Nibbles.Core;

public sealed record OpenTab(string Path, int Caret, bool Preview = false);

/// <summary>What was open in a folder.</summary>
public sealed record FolderState(IReadOnlyList<OpenTab> Tabs, string? Active);

public sealed record WindowLayout(
    double Width = 1200,
    double Height = 760,
    bool Maximized = false,
    double SideWidth = 280,
    bool SideShown = true,
    double TerminalHeight = 260);

/// <summary>What a later start brings back: the last folder, each folder's tabs, and the window's layout.</summary>
public sealed class Session
{
    private const int MostFolders = 30;

    public string? LastFolder { get; set; }

    /// <summary>The folders last left, the most recent first.</summary>
    public List<string> Recent { get; set; } = [];

    public WindowLayout Layout { get; set; } = new();

    /// <summary>By folder, the most recently left last.</summary>
    public Dictionary<string, FolderState> Folders { get; set; } = [];

    public FolderState? For(string folder) => Folders.GetValueOrDefault(Key(folder));

    public void Remember(string folder, FolderState state)
    {
        string key = Key(folder);
        // Taken out first, so that it goes back in as the newest.
        Dictionary<string, FolderState> kept = Folders.Where(entry => entry.Key != key)
            .TakeLast(MostFolders - 1)
            .ToDictionary();
        kept[key] = state;
        Folders = kept;
        LastFolder = folder;
        Recent = [folder, .. Recent.Where(entry => !string.Equals(
            System.IO.Path.TrimEndingDirectorySeparator(entry), System.IO.Path.TrimEndingDirectorySeparator(folder), StringComparison.OrdinalIgnoreCase))
            .Take(11)];
    }

    /// <summary>A session that cannot be read is not worth failing a start over.</summary>
    public static Session Load(string path)
    {
        try
        {
            Session session = JsonSerializer.Deserialize<Session>(File.ReadAllText(path)) ?? new();
            session.Folders ??= [];
            session.Layout ??= new();
            session.Recent ??= [];
            return session;
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or JsonException)
        {
            return new();
        }
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        string temporary = $"{path}.{Environment.ProcessId}.tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this));
        File.Move(temporary, path, overwrite: true);
    }

    private static string Key(string folder) =>
        System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(folder)).ToUpperInvariant();
}

using System.Text.Json.Serialization;
using Nibbles.Core.Files;
using Nibbles.Core.Text;
using Nibbles.Core.Theming;

namespace Nibbles.Core.State;

public sealed record OpenTab(string Path, int Caret, bool Preview = false, bool Pinned = false);

/// <summary>What was open in a folder, its bookmarks and the files opened lately, the latest first (each null in a session
/// written before there were any).</summary>
public sealed record FolderState(
    IReadOnlyList<OpenTab> Tabs,
    string? Active,
    IReadOnlyList<KeptBookmark>? Bookmarks = null,
    IReadOnlyList<string>? Recent = null);

public sealed record WindowLayout(
    double Width = 1200,
    double Height = 760,
    bool Maximized = false,
    double SideWidth = 280,
    bool SideShown = true,
    double TerminalHeight = 260,
    double RightWidth = 280,
    IReadOnlyList<string>? Open = null,
    IReadOnlyDictionary<string, ToolSpot>? Moved = null);

/// <summary>What a later start brings back: the last folder, each folder's tabs, and the window's layout.</summary>
public sealed class Session
{
    private const int MostFolders = 30;

    /// <summary>The commands kept as last run: a few, which are seen at a glance above the rest.</summary>
    public const int MostCommands = 5;

    public string? LastFolder { get; set; }

    /// <summary>The folders last left, the most recent first.</summary>
    public List<string> Recent { get; set; } = [];

    /// <summary>The names of the commands last run from the palette, the most recent first.</summary>
    public List<string> Commands { get; set; } = [];

    /// <summary>Puts a command first among those last run.</summary>
    public void Ran(string command) => Commands = [command, .. Commands.Where(name => name != command).Take(MostCommands - 1)];

    public WindowLayout Layout { get; set; } = new();

    /// <summary>By folder, the most recently left last.</summary>
    public Dictionary<string, FolderState> Folders { get; set; } = [];

    /// <summary>Whether a last folder that is the home folder has been forgotten (<see cref="ForgetHomeOnce"/>). False in a
    /// session kept before windows could have no folder, and in one an older version has written since.</summary>
    public bool HomeForgotten { get; set; }

    /// <summary>Forgets a last folder that is <paramref name="home"/>, the first time only: older versions opened home where
    /// there was no folder, and kept it as the person's own. It stays among the recent ones with its tabs.</summary>
    public void ForgetHomeOnce(string home)
    {
        if (!HomeForgotten && LastFolder is { Length: > 0 } last && Key(last) == Key(home))
        {
            LastFolder = null;
        }
        HomeForgotten = true;
    }

    /// <summary>What a folder was left with; null where nothing was kept, and always for a window with no folder.</summary>
    public FolderState? For(string? folder) => folder is null ? null : Folders.GetValueOrDefault(Key(folder));

    /// <summary>Keeps what a folder was left with. Which folder is the last one is said apart
    /// (<see cref="SetLastFolder"/>): a window behind another one is left without becoming the last. A window with no folder
    /// keeps nothing.</summary>
    public void Remember(string? folder, FolderState state)
    {
        if (folder is null)
        {
            return;
        }
        string key = Key(folder);
        // Taken out first, so that it goes back in as the newest.
        Dictionary<string, FolderState> kept = Folders.Where(entry => entry.Key != key)
            .TakeLast(MostFolders - 1)
            .ToDictionary();
        kept[key] = state;
        Folders = kept;
    }

    /// <summary>Makes a folder the last one, which the next start opens, and the first of the recent ones. A window with no
    /// folder leaves both as they are.</summary>
    public void SetLastFolder(string? folder)
    {
        if (folder is null)
        {
            return;
        }
        LastFolder = folder;
        Recent = [folder, .. Recent.Where(entry => !string.Equals(
            System.IO.Path.TrimEndingDirectorySeparator(entry), System.IO.Path.TrimEndingDirectorySeparator(folder), Paths.Comparison))
            .Take(11)];
    }

    /// <summary>The file this was loaded from, which says what was found in it; null for a session not loaded.</summary>
    [JsonIgnore]
    public KeptFile? Kept { get; private set; }

    /// <summary>A session that cannot be read is not worth failing a start over: an empty one takes its place, and the file
    /// is set aside or left unwritten (<see cref="KeptFile"/>).</summary>
    public static Session Load(string path) => Load(new KeptFile(path));

    public static Session Load(KeptFile file)
    {
        Session session = file.Read<Session>() ?? new();
        session.Folders ??= [];
        session.Layout ??= new();
        session.Recent ??= [];
        session.Commands ??= [];
        session.Kept = file;
        return session;
    }

    /// <summary>Keeps the session, unless the file it was loaded from is closed to writing.</summary>
    public void Save(string path) => (Kept is { } loaded && Paths.Same(loaded.Path, path) ? loaded : new KeptFile(path)).Write(this);

    private static string Key(string folder) => Paths.Key(folder);
}

using System.Text;
using Nibbles.Core.Remote;

namespace Nibbles.Testing;

/// <summary>
/// A server in memory, at the seam <see cref="IRemoteLinks"/> puts over SSH. It keeps a tree of files with inode numbers,
/// owners, groups, modes and links, knows its user's own uid, counts every login and operation, keeps each file's lengths in
/// order, and has a switch for each way a real server fails. One class, compiled into both test projects as a linked source
/// file (tests/Shared), so the unit tests and the window tests meet the same server.
/// </summary>
public sealed class FakeServer : IRemoteLinks
{
    /// <summary>Permission-denied words, as the server's own.</summary>
    public const string DeniedWords = "Permission denied";

    private readonly Lock gate = new();
    private readonly Dictionary<string, Node> nodes = new(StringComparer.Ordinal);
    private readonly List<string> log = [];
    private readonly List<FakeLink> links = [];
    private readonly List<FakeCommands> commandLinks = [];
    private readonly List<string> commandLines = [];
    private readonly List<string> commandInputs = [];
    private readonly HashSet<string> deniedReads = new(StringComparer.Ordinal);
    private readonly HashSet<string> deniedWrites = new(StringComparer.Ordinal);
    private readonly HashSet<string> crashing = new(StringComparer.Ordinal);
    private readonly HashSet<string> unwritableFolders = new(StringComparer.Ordinal);
    private readonly List<Func<string, bool>> badReads = [];
    private readonly List<string> secrets = [];
    private long nextInode = 100;
    private int? dropAfter;
    private bool dropOverFileOnly;
    private int? shortWrite;
    private TaskCompletionSource<bool>? held;
    private TaskCompletionSource<bool>? listGate;
    private int listingsToPass;
    private TaskCompletionSource<bool>? pieceGate;
    private int? dropAfterPieces;

    /// <summary>When every file was last modified: an hour before the server was made, in the viewer's own time as the real
    /// link gives it, so a listing and its shots do not depend on the time of day or the date.</summary>
    private readonly DateTimeOffset touched = Minute(DateTimeOffset.Now.AddHours(-1));

    public FakeServer()
    {
        AddFolder("/", 0x1ED, 0, 0);
        AddFolder(Home, 0x1ED, OurUid, OurGid);
    }

    /// <summary>The user's own number, which a file just made has as its owner.</summary>
    public uint OurUid { get; set; } = 1000;

    public uint OurGid { get; set; } = 1000;

    /// <summary>The groups the user may give a file to.</summary>
    public HashSet<uint> OurGroups { get; } = [1000];

    public string Home { get; } = "/home/user";

    /// <summary>The key the server shows.</summary>
    public string HostKeyType { get; set; } = "ssh-ed25519";

    public byte[] HostKey { get; set; } = Encoding.ASCII.GetBytes("fake-host-key-one");

    /// <summary>Where set, the one password the server takes; null takes any login that is not refused.</summary>
    public string? Password { get; set; }

    /// <summary>Where set, every login is refused with these words.</summary>
    public string? RefuseLogin { get; set; }

    /// <summary>Where true, the server logs in but has no SFTP.</summary>
    public bool NoSftp { get; set; }

    /// <summary>Where true, the server does not offer OpenSSH's posix-rename.</summary>
    public bool NoPosixRename { get; set; }

    /// <summary>Where set, a swap is refused with these words.</summary>
    public string? RefuseSwap { get; set; }

    /// <summary>Where true, a mode with setuid, setgid or sticky cannot be set (a bit the server refuses).</summary>
    public bool RefuseMode { get; set; }

    /// <summary>The links made, whether or not they logged in.</summary>
    public int Made { get; private set; }

    /// <summary>The links that have been let go.</summary>
    public int Ended { get; private set; }

    /// <summary>The times a link was asked to connect.</summary>
    public int Attempts { get; private set; }

    /// <summary>The times a login got as far as asking for the password or key: what the server's owner is alerted to.</summary>
    public int Authentications { get; private set; }

    /// <summary>The logins that succeeded.</summary>
    public int Logins { get; private set; }

    public int Listings { get; private set; }

    public int Reads { get; private set; }

    /// <summary>Every write: over a file, or into a new one.</summary>
    public int Writes { get; private set; }

    public int Stats { get; private set; }

    /// <summary>Every piece read or written through an open handle.</summary>
    public int Pieces { get; private set; }

    /// <summary>Whether a piece is waiting at the gate <see cref="HoldPiece"/> shut.</summary>
    public bool PieceWaiting { get; private set; }

    /// <summary>How often a link asked the server whether it has posix-rename.</summary>
    public int Probes { get; private set; }

    /// <summary>The keep-alive the last login was given.</summary>
    public TimeSpan KeepAlive { get; private set; }

    /// <summary>The secrets the server was given, in order: what a test checks is given once and never more.</summary>
    public IReadOnlyList<string> SecretsGiven
    {
        get
        {
            lock (gate)
            {
                return [.. secrets];
            }
        }
    }

    /// <summary>What was done, in order: <c>list /etc</c>, <c>create /etc/.x.tmp</c>, <c>mode ...</c>, <c>write ...</c>,
    /// <c>swap a b</c>, <c>delete ...</c>, <c>open-nontruncating ...</c> and the rest.</summary>
    public IReadOnlyList<string> Operations
    {
        get
        {
            lock (gate)
            {
                return [.. log];
            }
        }
    }

    /// <summary>How many operations began with a word.</summary>
    public int Count(string operation) => Operations.Count(line => line.Split(' ')[0] == operation);

    public IRemoteLink Make(Connection connection)
    {
        lock (gate)
        {
            Made++;
            FakeLink link = new(this);
            links.Add(link);
            return link;
        }
    }

    public IRemoteCommands MakeCommands(Connection connection)
    {
        lock (gate)
        {
            FakeCommands made = new(this);
            commandLinks.Add(made);
            return made;
        }
    }

    // ---- sudo ----

    /// <summary>What a line of a bad sudoers file is: a text holding it is refused by the fake <c>visudo</c>.</summary>
    public const string BadSudoersLine = "THIS IS NOT A SUDOERS LINE";

    /// <summary>A line that is good in its own file, but not with the rest of the sudoers configuration.</summary>
    public const string ClashingSudoersLine = "User_Alias WEB = someone";

    /// <summary>How sudo answers on this server.</summary>
    public FakeSudo Sudo { get; set; } = FakeSudo.None;

    /// <summary>Where true, the server has no <c>visudo</c>.</summary>
    public bool NoVisudo { get; set; }

    /// <summary>Where true, the server's <c>mv</c> has no <c>-T</c>, so the root script stops before it makes anything.</summary>
    public bool NoMoveOver { get; set; }

    /// <summary>Where true, the root script's save is done but the answer is lost: every login drops as it ends.</summary>
    public bool DropAfterCommand { get; set; }

    /// <summary>Done once on the tree right after the next root script succeeds, before anything reads the file back.</summary>
    public Action? AfterSudoSave { get; set; }

    /// <summary>Where true, the next root script is never started: every login drops as it arrives.</summary>
    public bool DropBeforeCommand { get; set; }

    /// <summary>Where true, the file the next root script puts reads back as other bytes, once.</summary>
    public bool SudoReadBackDiffers { get; set; }

    /// <summary>The command logins that succeeded (what a server's owner is alerted to, beside <see cref="Logins"/>).</summary>
    public int CommandLogins { get; private set; }

    /// <summary>The times a password was checked for sudo: one a try.</summary>
    public int SudoAttempts { get; private set; }

    /// <summary>Every command line run, in order.</summary>
    public IReadOnlyList<string> CommandLines
    {
        get
        {
            lock (gate)
            {
                return [.. commandLines];
            }
        }
    }

    /// <summary>The input each line was given, as text, in the same order (the password and its line break, or nothing).</summary>
    public IReadOnlyList<string> CommandInputs
    {
        get
        {
            lock (gate)
            {
                return [.. commandInputs];
            }
        }
    }

    /// <summary>The file may be read only by root: SFTP reads of it are Permission denied, <c>sudo cat</c> is not.</summary>
    public void RootOnly(string path) => DenyRead(path);

    // ---- what a test sets up and looks at ----

    public void AddFolder(string path, int mode = 0x1ED, uint uid = 1000, uint gid = 1000)
    {
        lock (gate)
        {
            EnsureParents(path);
            nodes[path] = New(RemoteKind.Folder, mode, uid, gid, []);
        }
    }

    public void AddFile(string path, string text, int mode = 0x1A4, uint uid = 1000, uint gid = 1000, DateTimeOffset? modified = null) =>
        AddFile(path, Encoding.UTF8.GetBytes(text), mode, uid, gid, modified);

    public void AddFile(string path, byte[] bytes, int mode = 0x1A4, uint uid = 1000, uint gid = 1000, DateTimeOffset? modified = null)
    {
        lock (gate)
        {
            EnsureParents(path);
            Node node = New(RemoteKind.File, mode, uid, gid, bytes);
            if (modified is { } when)
            {
                node.Modified = when;
            }
            nodes[path] = node;
        }
    }

    /// <summary>A folder, and all in it, taken away and a link put at its name: what someone who can write its parent may do.</summary>
    public void TurnIntoLink(string path, string target)
    {
        lock (gate)
        {
            foreach (string inside in nodes.Keys.Where(key => key.StartsWith(path + "/", StringComparison.Ordinal)).ToList())
            {
                nodes.Remove(inside);
            }
        }
        AddLink(path, target);
    }

    /// <summary>A link to the path; it leads to a folder where that is one.</summary>
    public void AddLink(string path, string target)
    {
        lock (gate)
        {
            EnsureParents(path);
            Node node = New(RemoteKind.Link, 0x1FF, OurUid, OurGid, []);
            node.Target = target;
            nodes[path] = node;
        }
    }

    /// <summary>Another writer changes a file: its bytes, and its time moves on.</summary>
    public void Change(string path, string text)
    {
        lock (gate)
        {
            Node node = nodes[path];
            node.Bytes = Encoding.UTF8.GetBytes(text);
            node.Lengths.Add(node.Bytes.Length);
            node.Modified = node.Modified.AddSeconds(5);
        }
    }

    public bool Exists(string path)
    {
        lock (gate)
        {
            return nodes.ContainsKey(path);
        }
    }

    public byte[] Bytes(string path)
    {
        lock (gate)
        {
            return [.. nodes[path].Bytes];
        }
    }

    public string Text(string path) => Encoding.UTF8.GetString(Bytes(path));

    /// <summary>The file's inode: a swap gives the path a new one, a write in place keeps it.</summary>
    public long Inode(string path)
    {
        lock (gate)
        {
            return nodes[path].Inode;
        }
    }

    /// <summary>Changes a file's mode behind the page's back, as another login would.</summary>
    public void Chmod(string path, int mode)
    {
        lock (gate)
        {
            nodes[path].Mode = mode;
        }
    }

    public int ModeOf(string path)
    {
        lock (gate)
        {
            return nodes[path].Mode;
        }
    }

    public uint OwnerOf(string path)
    {
        lock (gate)
        {
            return nodes[path].Uid;
        }
    }

    public uint GroupOf(string path)
    {
        lock (gate)
        {
            return nodes[path].Gid;
        }
    }

    /// <summary>Every length the file has had, in order, the first one it was made with.</summary>
    public IReadOnlyList<long> Lengths(string path)
    {
        lock (gate)
        {
            return [.. nodes[path].Lengths];
        }
    }

    /// <summary>The names in a folder.</summary>
    public IReadOnlyList<string> Names(string folder)
    {
        lock (gate)
        {
            return [.. nodes.Keys.Where(path => path != "/" && RemotePath.Parent(path) == folder).Select(RemotePath.Name).Order(StringComparer.Ordinal)];
        }
    }

    // ---- the switches ----

    /// <summary>The folder (or file) may not be read: listing or reading it is Permission denied.</summary>
    public void DenyRead(string path)
    {
        lock (gate)
        {
            deniedReads.Add(path);
        }
    }

    /// <summary>Looking at the path fails with a fault nobody expected (not a <c>RemoteFailure</c>), as a bug would.</summary>
    public void Crash(string path)
    {
        lock (gate)
        {
            crashing.Add(path);
        }
    }

    /// <summary>The file may not be written to.</summary>
    public void DenyWrite(string path)
    {
        lock (gate)
        {
            deniedWrites.Add(path);
        }
    }

    /// <summary>No file can be made in the folder.</summary>
    public void Unwritable(string folder)
    {
        lock (gate)
        {
            unwritableFolders.Add(folder);
        }
    }

    /// <summary>The next read of the path after a write to it (or a swap onto it) gives other bytes, once.</summary>
    public void ReadBackDiffers(string path) => ReadBackDiffers(candidate => candidate == path);

    /// <summary>The same for any path the test accepts: a temporary file's name is not known beforehand.</summary>
    public void ReadBackDiffers(Func<string, bool> accepts)
    {
        lock (gate)
        {
            badReads.Add(accepts);
        }
    }

    /// <summary>The next write puts down this many bytes and the link drops. A write over a file leaves the start of the new
    /// bytes over the end of the old; a write into a new file leaves the start. With <paramref name="overFile"/>, only a write
    /// over a file that is there is cut (a backup or a temporary file is written whole first).</summary>
    public void DropMidWrite(int afterBytes, bool overFile = false)
    {
        lock (gate)
        {
            dropAfter = afterBytes;
            dropOverFileOnly = overFile;
        }
    }

    /// <summary>The next write into a new file keeps only this many bytes and says nothing.</summary>
    public void ShortWriteInto(int keep)
    {
        lock (gate)
        {
            shortWrite = keep;
        }
    }

    /// <summary>Every open link drops, now: the session is gone, and nothing is said but the drop.</summary>
    public void Drop()
    {
        FakeLink[] open;
        FakeCommands[] openCommands;
        lock (gate)
        {
            open = [.. links.Where(link => link.Connected && !link.Gone)];
            openCommands = [.. commandLinks.Where(commands => commands.Connected && !commands.Gone)];
            foreach (FakeLink link in open)
            {
                link.Gone = true;
            }
            foreach (FakeCommands commands in openCommands)
            {
                commands.Gone = true;
            }
        }
        foreach (FakeLink link in open)
        {
            link.RaiseDropped();
        }
        foreach (FakeCommands commands in openCommands)
        {
            commands.RaiseDropped();
        }
    }

    /// <summary>Every piece read or written through an open handle waits, inside the call that makes it, until
    /// <see cref="ReleasePiece"/>: the session is held for that piece, as a real round trip holds it.</summary>
    public void HoldPiece()
    {
        lock (gate)
        {
            pieceGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void ReleasePiece()
    {
        lock (gate)
        {
            pieceGate?.TrySetResult(true);
            pieceGate = null;
        }
    }

    /// <summary>Whether a listing is waiting at the gate <see cref="HoldListing"/> shut.</summary>
    public bool ListingWaiting { get; private set; }

    /// <summary>After <paramref name="after"/> more listings, every listing of a folder waits, inside the call, until
    /// <see cref="ReleaseListing"/> (or its caller stops it).</summary>
    public void HoldListing(int after = 0)
    {
        lock (gate)
        {
            listingsToPass = after;
            listGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void ReleaseListing()
    {
        lock (gate)
        {
            listGate?.TrySetResult(true);
            listGate = null;
        }
    }

    /// <summary>After this many more pieces, the next one drops the link.</summary>
    public void DropAfterPieces(int pieces)
    {
        lock (gate)
        {
            dropAfterPieces = pieces;
        }
    }

    /// <summary>Logins wait, in <see cref="RemoteState.Connecting"/>, until <see cref="ReleaseLogins"/>.</summary>
    public void HoldLogins()
    {
        lock (gate)
        {
            held = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void ReleaseLogins()
    {
        lock (gate)
        {
            held?.TrySetResult(true);
            held = null;
        }
    }

    // ---- the tree ----

    private static DateTimeOffset Minute(DateTimeOffset time) => time - TimeSpan.FromTicks(time.Ticks % TimeSpan.TicksPerMinute);

    private Node New(RemoteKind kind, int mode, uint uid, uint gid, byte[] bytes)
    {
        Node node = new() { Inode = nextInode++, Kind = kind, Mode = mode, Uid = uid, Gid = gid, Bytes = bytes, Modified = touched };
        node.Lengths.Add(bytes.Length);
        return node;
    }

    private void EnsureParents(string path)
    {
        string parent = RemotePath.Parent(path);
        if (path != "/" && !nodes.ContainsKey(parent))
        {
            EnsureParents(parent);
            nodes[parent] = New(RemoteKind.Folder, 0x1ED, 0, 0, []);
        }
    }

    /// <summary>The node a path names, as a server finds it: a link to a folder on the way is followed, and the last name's
    /// link where asked, up to eight links in all.</summary>
    private (string Path, Node Node)? Resolve(string path, bool follow)
    {
        int links = 0;
        return Walk(RemotePath.Normalize(path), follow, ref links);
    }

    private (string Path, Node Node)? Walk(string path, bool follow, ref int links)
    {
        if (path == "/")
        {
            return nodes.TryGetValue("/", out Node? root) ? ("/", root) : null;
        }
        string at = "/";
        string[] names = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (int index = 0; index < names.Length; index++)
        {
            string next = RemotePath.Combine(at, names[index]);
            if (!nodes.TryGetValue(next, out Node? node))
            {
                return null;
            }
            bool last = index == names.Length - 1;
            if (node.Kind == RemoteKind.Link && (!last || follow))
            {
                if (++links > 8)
                {
                    return null;
                }
                string target = node.Target!.StartsWith('/') ? node.Target : RemotePath.Combine(at, node.Target);
                if (Walk(RemotePath.Normalize(target), follow: true, ref links) is not { } found)
                {
                    return null;
                }
                if (last)
                {
                    return found;
                }
                at = found.Path;
                continue;
            }
            if (last)
            {
                return (next, node);
            }
            at = next;
        }
        return null;
    }

    private RemoteEntry Entry(string path, Node node)
    {
        bool leads = node.Kind == RemoteKind.Link && Resolve(path, follow: true) is { Node.Kind: RemoteKind.Folder };
        return new RemoteEntry(RemotePath.Name(path), path, node.Kind, node.Mode, node.Uid, node.Gid, node.Bytes.Length, node.Modified, leads);
    }

    /// <summary>A node and everything under it put at a new path.</summary>
    private void MoveTree(string from, string to)
    {
        string prefix = from == "/" ? "/" : from + "/";
        foreach (string path in nodes.Keys.Where(path => path.StartsWith(prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList())
        {
            Node child = nodes[path];
            nodes.Remove(path);
            nodes[RemotePath.Combine(to, path[prefix.Length..])] = child;
        }
        Node node = nodes[from];
        nodes.Remove(from);
        nodes[to] = node;
    }

    private static RemoteFailure NotFound(string path) => new(RemoteFailureKind.NotFound, $"{path}: No such file");

    private static RemoteFailure Denied() => new(RemoteFailureKind.Denied, DeniedWords);

    private void Record(string line) => log.Add(line);

    // ---- what sudo does, as root, on the tree ----

    private static RemoteCommandResult Said(int exit, string errors, byte[]? output = null) => new(exit, output ?? [], errors);

    /// <summary>The words of a line as a shell reads them, single quotes, <c>\'</c> and <c>\\</c> only: what <see cref="PosixShell.Quote"/> writes.</summary>
    private static List<string> ShellWords(string line)
    {
        List<string> words = [];
        StringBuilder word = new();
        bool inWord = false, quoted = false;
        for (int at = 0; at < line.Length; at++)
        {
            char c = line[at];
            if (quoted)
            {
                if (c == '\'')
                {
                    quoted = false;
                }
                else
                {
                    word.Append(c);
                }
            }
            else if (c == '\'')
            {
                quoted = true;
                inWord = true;
            }
            else if (c == '\\' && at + 1 < line.Length && line[at + 1] is '\'' or '\\')
            {
                word.Append(line[at + 1]);
                inWord = true;
                at++;
            }
            else if (c == ' ')
            {
                if (inWord)
                {
                    words.Add(word.ToString());
                    word.Clear();
                    inWord = false;
                }
            }
            else
            {
                word.Append(c);
                inWord = true;
            }
        }
        if (inWord)
        {
            words.Add(word.ToString());
        }
        return words;
    }

    /// <summary>Runs one command line as the fake sudo: the answer, and whether every login drops after it.</summary>
    private RemoteCommandResult RunCommand(FakeCommands who, string line, byte[] input, long most)
    {
        bool dropNow = false;
        RemoteCommandResult result;
        lock (gate)
        {
            if (who.Gone || !who.Connected)
            {
                throw new RemoteFailure(RemoteFailureKind.Dropped, "The session is not open");
            }
            commandLines.Add(line);
            commandInputs.Add(Encoding.UTF8.GetString(input));
            result = Sudoing(line, input, most, ref dropNow);
        }
        if (dropNow)
        {
            Drop();
            throw new RemoteFailure(RemoteFailureKind.Dropped, "Connection reset by peer");
        }
        return result;
    }

    private RemoteCommandResult Sudoing(string line, byte[] input, long most, ref bool dropNow)
    {
        const string prefix = "env LC_ALL=C sudo ";
        const string noPassword = "-n -- ", withPassword = "-S -p '' -- ";
        if (!line.StartsWith(prefix, StringComparison.Ordinal))
        {
            return Said(127, "the fake server runs only sudo lines");
        }
        string rest = line[prefix.Length..];
        bool password;
        if (rest.StartsWith(noPassword, StringComparison.Ordinal))
        {
            password = false;
            rest = rest[noPassword.Length..];
        }
        else if (rest.StartsWith(withPassword, StringComparison.Ordinal))
        {
            password = true;
            rest = rest[withPassword.Length..];
        }
        else
        {
            return Said(127, "the fake server does not know these sudo flags");
        }
        if (Authorize(password, input) is { } refused)
        {
            return refused;
        }
        List<string> words = ShellWords(rest);
        switch (words[0])
        {
            case "true":
                return Said(0, string.Empty);
            case "sh" when words.Count == 5 && words[2] == SudoCommand.ReadScript:
                // The read-back script: a plain file only, never a link or anything else.
                return Resolve(words[4], follow: false) is { Node.Kind: RemoteKind.File } ? Catting(words[4], most) : Said((int)SudoStep.Resolve, string.Empty);
            case "sh":
                if (DropBeforeCommand)
                {
                    DropBeforeCommand = false;
                    dropNow = true;
                    return Said(0, string.Empty);
                }
                RemoteCommandResult done = RootScript(words);
                if (done.Exit == 0 && AfterSudoSave is { } after)
                {
                    AfterSudoSave = null;
                    after();
                }
                if (DropAfterCommand && done.Exit == 0)
                {
                    DropAfterCommand = false;
                    dropNow = true;
                }
                return done;
            default:
                return Said(127, $"{words[0]}: command not found");
        }
    }

    private RemoteCommandResult? Authorize(bool password, byte[] input)
    {
        switch (Sudo.Kind)
        {
            case FakeSudoKind.None:
                return Said(127, "env: 'sudo': No such file or directory");
            case FakeSudoKind.NeedsTty:
                return Said(1, "sudo: sorry, you must have a tty to run sudo");
            case FakeSudoKind.NotAllowed:
                return Said(1, Sudo.Rust ? "sudo: I'm sorry me. I'm afraid I can't do that" : "me is not in the sudoers file.");
            case FakeSudoKind.NoPassword:
                return null;
            default:
                if (!password)
                {
                    return Said(1, Sudo.Rust ? "sudo: interactive authentication is required" : "sudo: a password is required");
                }
                SudoAttempts++;
                return Encoding.UTF8.GetString(input) == Sudo.Text + "\n"
                    ? null
                    : Said(1, Sudo.Rust
                        ? "\nsudo: Authentication failed, try again.\n\nsudo: Authentication required but not attempted"
                        : "Sorry, try again.\n\nsudo: no password was provided\nsudo: 1 incorrect password attempt");
        }
    }

    private RemoteCommandResult Catting(string path, long most)
    {
        if (Resolve(path, follow: true) is not { Node.Kind: RemoteKind.File } at)
        {
            return Said(1, $"cat: {path}: No such file or directory");
        }
        if (at.Node.Bytes.Length > most)
        {
            throw new RemoteFailure(RemoteFailureKind.TooLarge, $"The command said more than {most} bytes");
        }
        byte[] bytes = [.. at.Node.Bytes];
        if (at.Node.BadNextRead)
        {
            at.Node.BadNextRead = false;
            bytes = bytes.Length == 0 ? [0x58] : [(byte)(bytes[0] ^ 1), .. bytes.AsSpan(1)];
        }
        return Said(0, string.Empty, bytes);
    }

    /// <summary>The root script of <see cref="SudoCommand.Script"/>, step by step on the tree. The exit codes are the script's.</summary>
    private RemoteCommandResult RootScript(List<string> words)
    {
        // sh -c <script> nibbles-sudo <copy> <target> <beside> <uid:gid> <mode> <place>
        if (words.Count != 10 || words[2] != SudoCommand.Script)
        {
            return Said(127, "the fake server runs only the script of SudoCommand");
        }
        (string copy, string target, string beside, string owner, string mode, string place) =
            (words[4], words[5], words[6], words[7], words[8], words[9]);
        // A link at the name is refused, and the name's folder must be the one the program found.
        string? folder = Resolve(RemotePath.Parent(target), follow: true)?.Path;
        if (Resolve(target, follow: false) is { Node.Kind: RemoteKind.Link } || folder is null || folder != place)
        {
            return Said((int)SudoStep.Resolve, string.Empty);
        }
        string real = RemotePath.Combine(folder, RemotePath.Name(target));
        bool sudoers = real == "/etc/sudoers" || real.StartsWith("/etc/sudoers.d/", StringComparison.Ordinal);
        // As the script: a sudoers file asks for visudo first, then the room's probe finds mv without -T.
        if (NoMoveOver && !(sudoers && NoVisudo))
        {
            return Said((int)SudoStep.NoMoveOver, string.Empty);
        }
        if (sudoers)
        {
            return CheckedSwap(copy, real, beside);
        }
        string[] ids = owner.Split(':');
        uint uid = uint.Parse(ids[0], System.Globalization.CultureInfo.InvariantCulture);
        uint gid = uint.Parse(ids[1], System.Globalization.CultureInfo.InvariantCulture);
        int bits = Convert.ToInt32(mode, 8);
        if (!nodes.TryGetValue(copy, out Node? source))
        {
            return Said((int)SudoStep.Copy, $"cat: {copy}: No such file or directory");
        }
        nodes.Remove(real);
        nodes[real] = New(RemoteKind.File, bits, uid, gid, [.. source.Bytes]);
        ArmSudoReadBack(nodes[real]);
        return Said(0, string.Empty);
    }

    /// <summary>A sudoers file: a copy beside it in its folder, root 0440, checked by the fake <c>visudo</c>, then swapped in.</summary>
    private RemoteCommandResult CheckedSwap(string copy, string real, string beside)
    {
        if (NoVisudo)
        {
            return Said((int)SudoStep.NoVisudo, string.Empty);
        }
        if (!nodes.TryGetValue(copy, out Node? source))
        {
            return Said((int)SudoStep.Copy, $"cat: {copy}: No such file or directory");
        }
        string checkedCopy = SudoCommand.CheckedCopy(real, beside);
        string[] lines = Encoding.UTF8.GetString(source.Bytes).Split('\n');
        int bad = Array.FindIndex(lines, text => text.Trim() == BadSudoersLine);
        if (bad >= 0)
        {
            return Said((int)SudoStep.Check, $"{checkedCopy}:{bad + 1}:1: syntax error\n{BadSudoersLine}\n^");
        }
        // Good alone, but not with the rest: the script swaps it in, checks the whole configuration, and puts the old file back.
        int clash = Array.FindIndex(lines, text => text.Trim() == ClashingSudoersLine);
        if (clash >= 0)
        {
            return Said((int)SudoStep.Check, $"{real}:{clash + 1}:1: Alias \"WEB\" already defined\n{ClashingSudoersLine}\n^");
        }
        nodes[real] = New(RemoteKind.File, 0x120, 0, 0, [.. source.Bytes]);
        ArmSudoReadBack(nodes[real]);
        return Said(0, string.Empty);
    }

    private void ArmSudoReadBack(Node node)
    {
        if (SudoReadBackDiffers)
        {
            SudoReadBackDiffers = false;
            node.BadNextRead = true;
        }
    }

    private sealed class Node
    {
        public long Inode { get; init; }

        public RemoteKind Kind { get; init; }

        public int Mode { get; set; }

        public uint Uid { get; set; }

        public uint Gid { get; set; }

        public byte[] Bytes { get; set; } = [];

        public DateTimeOffset Modified { get; set; }

        public string? Target { get; set; }

        public bool BadNextRead { get; set; }

        public List<long> Lengths { get; } = [];
    }

    /// <summary>The second login, which runs commands: logged in as the link is, counted apart.</summary>
    private sealed class FakeCommands(FakeServer server) : IRemoteCommands
    {
        private bool disposed;

        public bool Connected { get; private set; }

        public bool Gone { get; set; }

        public event Action<RemoteFailure>? Dropped;

        public void RaiseDropped() =>
            Dropped?.Invoke(new RemoteFailure(RemoteFailureKind.Dropped, "Connection reset by peer"));

        public async Task ConnectAsync(RemoteLogin login, CancellationToken cancel = default)
        {
            lock (server.gate)
            {
                server.KeepAlive = login.KeepAlive;
            }
            await login.AcceptHostAsync(server.HostKeyType, server.HostKey);
            lock (server.gate)
            {
                server.Authentications++;
            }
            if (server.RefuseLogin is { } refused)
            {
                throw new RemoteFailure(RemoteFailureKind.Refused, refused);
            }
            if (server.Password is { } expected)
            {
                string? given = login.Secret ?? await login.Ask("Password: ");
                if (given is null)
                {
                    throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
                }
                lock (server.gate)
                {
                    server.secrets.Add(given);
                }
                if (given != expected)
                {
                    throw new RemoteFailure(RemoteFailureKind.Refused, "Permission denied (password).");
                }
            }
            else if (login.Secret is { } offered)
            {
                lock (server.gate)
                {
                    server.secrets.Add(offered);
                }
            }
            lock (server.gate)
            {
                server.CommandLogins++;
                Connected = true;
            }
        }

        public Task<RemoteCommandResult> RunAsync(string line, ReadOnlyMemory<byte> input, long most, CancellationToken cancel = default)
        {
            if (disposed)
            {
                return Task.FromException<RemoteCommandResult>(new RemoteFailure(RemoteFailureKind.Dropped, "The session is not open"));
            }
            try
            {
                return Task.FromResult(server.RunCommand(this, line, input.ToArray(), most));
            }
            catch (RemoteFailure failed)
            {
                return Task.FromException<RemoteCommandResult>(failed);
            }
        }

        public void Dispose() => disposed = true;
    }

    private sealed class FakeLink(FakeServer server) : IRemoteLink
    {
        private bool probed;
        private bool disposed;

        public bool Connected { get; private set; }

        public bool Gone { get; set; }

        public string Home => server.Home;

        public event Action<RemoteFailure>? Dropped;

        public void RaiseDropped() =>
            Dropped?.Invoke(new RemoteFailure(RemoteFailureKind.Dropped, "Connection reset by peer"));

        public async Task ConnectAsync(RemoteLogin login, CancellationToken cancel = default)
        {
            TaskCompletionSource<bool>? wait;
            lock (server.gate)
            {
                server.Attempts++;
                server.KeepAlive = login.KeepAlive;
                wait = server.held;
            }
            if (wait is not null)
            {
                await wait.Task.WaitAsync(cancel);
            }
            await login.AcceptHostAsync(server.HostKeyType, server.HostKey);
            lock (server.gate)
            {
                server.Authentications++;
            }
            if (server.RefuseLogin is { } refused)
            {
                throw new RemoteFailure(RemoteFailureKind.Refused, refused);
            }
            if (server.Password is { } expected)
            {
                string? given = login.Secret ?? await login.Ask("Password: ");
                if (given is null)
                {
                    throw new RemoteFailure(RemoteFailureKind.Refused, "The login was cancelled.");
                }
                lock (server.gate)
                {
                    server.secrets.Add(given);
                }
                if (given != expected)
                {
                    throw new RemoteFailure(RemoteFailureKind.Refused, "Permission denied (password).");
                }
            }
            else if (login.Secret is { } offered)
            {
                lock (server.gate)
                {
                    server.secrets.Add(offered);
                }
            }
            if (server.NoSftp)
            {
                throw new RemoteFailure(RemoteFailureKind.NoSftp, "This server does not offer SFTP");
            }
            lock (server.gate)
            {
                server.Logins++;
                Connected = true;
            }
        }

        public async Task<IReadOnlyList<RemoteEntry>> ListAsync(string folder, CancellationToken cancel = default)
        {
            Task? wait;
            lock (server.gate)
            {
                wait = server.listGate?.Task;
                if (wait is not null && server.listingsToPass > 0)
                {
                    server.listingsToPass--;
                    wait = null;
                }
                server.ListingWaiting = wait is not null;
            }
            if (wait is not null)
            {
                try
                {
                    await wait.WaitAsync(cancel);
                }
                finally
                {
                    lock (server.gate)
                    {
                        server.ListingWaiting = false;
                    }
                }
            }
            return await ListNowAsync(folder);
        }

        private Task<IReadOnlyList<RemoteEntry>> ListNowAsync(string folder) => Run(() =>
        {
            server.Listings++;
            server.Record("list " + folder);
            (string Path, Node Node) at = server.Resolve(folder, true) ?? throw NotFound(folder);
            if (at.Node.Kind != RemoteKind.Folder)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{folder}: Not a directory");
            }
            if (server.deniedReads.Contains(at.Path))
            {
                throw Denied();
            }
            return (IReadOnlyList<RemoteEntry>)[.. server.nodes
                .Where(pair => pair.Key != "/" && RemotePath.Parent(pair.Key) == at.Path)
                .Select(pair => server.Entry(pair.Key, pair.Value))];
        });

        public Task<RemoteEntry> StatAsync(string path, bool follow, CancellationToken cancel = default) => Run(() =>
        {
            server.Stats++;
            server.Record("stat " + path);
            if (server.crashing.Contains(path))
            {
                throw new InvalidOperationException("The fake server was told to fault on " + path);
            }
            (string Path, Node Node) at = server.Resolve(path, follow) ?? throw NotFound(path);
            return server.Entry(path, at.Node) with { Name = RemotePath.Name(path), FullPath = path };
        });

        public Task<byte[]> ReadAsync(string path, long most, CancellationToken cancel = default) => Run(() =>
        {
            server.Reads++;
            server.Record("read " + path);
            (string Path, Node Node) at = server.Resolve(path, true) ?? throw NotFound(path);
            if (at.Node.Kind != RemoteKind.File)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Is a directory");
            }
            if (server.deniedReads.Contains(at.Path))
            {
                throw Denied();
            }
            if (at.Node.Bytes.Length > most)
            {
                throw new RemoteFailure(RemoteFailureKind.TooLarge, $"{path} is longer than {most} bytes");
            }
            byte[] bytes = [.. at.Node.Bytes];
            if (at.Node.BadNextRead)
            {
                at.Node.BadNextRead = false;
                bytes = bytes.Length == 0 ? [0x58] : [(byte)(bytes[0] ^ 1), .. bytes.AsSpan(1)];
            }
            return bytes;
        });

        public Task WriteOverAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default) => Run(() =>
        {
            server.Writes++;
            server.Record("open-nontruncating " + path);
            (string Path, Node Node) at = server.Resolve(path, true) ?? throw NotFound(path);
            if (at.Node.Kind != RemoteKind.File)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Is a directory");
            }
            if (server.deniedWrites.Contains(at.Path))
            {
                throw Denied();
            }
            server.Record("write " + at.Path);
            byte[] old = at.Node.Bytes;
            byte[] data = bytes.ToArray();
            if (server.dropAfter is { } cut)
            {
                // The start of the new text over the old text's end, never an empty file.
                server.dropAfter = null;
                int keep = Math.Min(cut, data.Length);
                at.Node.Bytes = [.. data.AsSpan(0, keep), .. old.AsSpan(Math.Min(keep, old.Length))];
                at.Node.Lengths.Add(at.Node.Bytes.Length);
                throw server.DropFrom(this);
            }
            // Written from offset 0 over what is there (the file is as long as the longer for a moment), then cut to length.
            at.Node.Bytes = [.. data, .. old.AsSpan(Math.Min(data.Length, old.Length))];
            at.Node.Lengths.Add(at.Node.Bytes.Length);
            at.Node.Bytes = data;
            at.Node.Lengths.Add(data.Length);
            at.Node.Modified = at.Node.Modified.AddSeconds(5);
            server.ArmBadRead(at.Path, at.Node);
        });

        public Task<string> CanonicalFolderAsync(string folder, CancellationToken cancel = default) => Run(() =>
        {
            server.Record("canonical " + folder);
            (string Path, Node Node) at = server.Resolve(folder, true) ?? throw NotFound(folder);
            return at.Node.Kind == RemoteKind.Folder ? at.Path : throw new RemoteFailure(RemoteFailureKind.Failed, $"{folder}: Not a directory");
        });

        public Task CreateNewAsync(string path, CancellationToken cancel = default) => Run(() =>
        {
            server.Record("create " + path);
            string parent = RemotePath.Parent(path);
            if (server.Resolve(parent, true) is not { Node.Kind: RemoteKind.Folder })
            {
                throw NotFound(parent);
            }
            if (server.unwritableFolders.Contains(parent))
            {
                throw Denied();
            }
            if (server.nodes.ContainsKey(path))
            {
                throw new RemoteFailure(RemoteFailureKind.Exists, $"{path}: File exists");
            }
            server.nodes[path] = server.New(RemoteKind.File, 0x1A4, server.OurUid, server.OurGid, []);
        });

        public Task WriteNewAsync(string path, ReadOnlyMemory<byte> bytes, CancellationToken cancel = default) => Run(() =>
        {
            server.Writes++;
            server.Record("write " + path);
            Node node = (server.Resolve(path, true) ?? throw NotFound(path)).Node;
            byte[] data = bytes.ToArray();
            if (server.dropAfter is { } cut && !server.dropOverFileOnly)
            {
                server.dropAfter = null;
                node.Bytes = data[..Math.Min(cut, data.Length)];
                node.Lengths.Add(node.Bytes.Length);
                throw server.DropFrom(this);
            }
            if (server.shortWrite is { } keep)
            {
                server.shortWrite = null;
                data = data[..Math.Min(keep, data.Length)];
            }
            node.Bytes = data;
            node.Lengths.Add(data.Length);
            server.ArmBadRead(path, node);
        });

        public Task SetModeAsync(string path, int mode, CancellationToken cancel = default) => Run(() =>
        {
            server.Record($"mode {path} {Convert.ToString(mode, 8)}");
            if (server.RefuseMode && (mode & (RemoteEntry.SetUid | RemoteEntry.SetGid | RemoteEntry.Sticky)) != 0)
            {
                throw new RemoteFailure(RemoteFailureKind.Unsupported, "The server would not set that mode.");
            }
            (server.Resolve(path, true) ?? throw NotFound(path)).Node.Mode = mode & RemoteEntry.ModeBits;
        });

        public Task SetGroupAsync(string path, uint gid, CancellationToken cancel = default) => Run(() =>
        {
            server.Record($"group {path} {gid}");
            Node node = (server.Resolve(path, true) ?? throw NotFound(path)).Node;
            if (!server.OurGroups.Contains(gid))
            {
                throw Denied();
            }
            node.Gid = gid;
        });

        public Task<bool> HasPosixRenameAsync(CancellationToken cancel = default) => Run(() =>
        {
            if (!probed)
            {
                probed = true;
                server.Probes++;
                server.Record("probe");
            }
            return !server.NoPosixRename;
        });

        public Task SwapAsync(string from, string to, CancellationToken cancel = default) => Run(() =>
        {
            server.Record($"swap {from} {to}");
            if (server.RefuseSwap is { } words)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, words);
            }
            if (!server.nodes.TryGetValue(from, out Node? node))
            {
                throw NotFound(from);
            }
            server.nodes.Remove(to);
            server.MoveTree(from, to);
            server.ArmBadRead(to, node);
        });

        public Task DeleteAsync(string path, CancellationToken cancel = default) => Run(() =>
        {
            server.Record("delete " + path);
            if (!server.nodes.TryGetValue(path, out Node? node))
            {
                throw NotFound(path);
            }
            if (node.Kind == RemoteKind.Folder)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Is a directory");
            }
            if (server.unwritableFolders.Contains(RemotePath.Parent(path)))
            {
                throw Denied();
            }
            server.nodes.Remove(path);
        });

        public Task RenameAsync(string from, string to, CancellationToken cancel = default) => Run(() =>
        {
            server.Record($"rename {from} {to}");
            // As a server: a link to a folder on the way to either name is followed, the last name is not.
            string written = from;
            if (server.Resolve(RemotePath.Parent(from), true) is { Node.Kind: RemoteKind.Folder } source)
            {
                from = RemotePath.Combine(source.Path, RemotePath.Name(from));
            }
            if (!server.nodes.ContainsKey(from))
            {
                throw NotFound(written);
            }
            string parent = RemotePath.Parent(to);
            if (server.Resolve(parent, true) is not { Node.Kind: RemoteKind.Folder } into)
            {
                throw NotFound(parent);
            }
            to = RemotePath.Combine(into.Path, RemotePath.Name(to));
            if (server.nodes.ContainsKey(to))
            {
                throw new RemoteFailure(RemoteFailureKind.Exists, $"{to}: File exists");
            }
            if (server.unwritableFolders.Contains(RemotePath.Parent(from)) || server.unwritableFolders.Contains(parent))
            {
                throw Denied();
            }
            server.MoveTree(from, to);
        });

        public Task CreateFolderAsync(string path, CancellationToken cancel = default) => Run(() =>
        {
            server.Record("mkdir " + path);
            string parent = RemotePath.Parent(path);
            if (server.Resolve(parent, true) is not { Node.Kind: RemoteKind.Folder })
            {
                throw NotFound(parent);
            }
            if (server.unwritableFolders.Contains(parent))
            {
                throw Denied();
            }
            if (server.nodes.ContainsKey(path))
            {
                throw new RemoteFailure(RemoteFailureKind.Exists, $"{path}: File exists");
            }
            server.nodes[path] = server.New(RemoteKind.Folder, 0x1ED, server.OurUid, server.OurGid, []);
        });

        public Task DeleteFolderAsync(string path, CancellationToken cancel = default) => Run(() =>
        {
            server.Record("rmdir " + path);
            if (!server.nodes.TryGetValue(path, out Node? node))
            {
                throw NotFound(path);
            }
            if (node.Kind != RemoteKind.Folder)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Not a directory");
            }
            if (server.unwritableFolders.Contains(RemotePath.Parent(path)))
            {
                throw Denied();
            }
            if (server.nodes.Keys.Any(other => other != path && RemotePath.Parent(other) == path))
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Directory not empty");
            }
            server.nodes.Remove(path);
        });

        public Task<IRemoteFile> OpenAsync(string path, RemoteOpen mode, CancellationToken cancel = default) => Run(() =>
        {
            server.Record((mode == RemoteOpen.Read ? "open-read " : "open-write ") + path);
            (string Path, Node Node) at = server.Resolve(path, true) ?? throw NotFound(path);
            if (at.Node.Kind != RemoteKind.File)
            {
                throw new RemoteFailure(RemoteFailureKind.Failed, $"{path}: Is a directory");
            }
            if (mode == RemoteOpen.Read ? server.deniedReads.Contains(at.Path) : server.deniedWrites.Contains(at.Path))
            {
                throw Denied();
            }
            return (IRemoteFile)new FakeFile(server, this, at.Path, at.Node, mode);
        });

        public void Dispose()
        {
            lock (server.gate)
            {
                server.Ended += disposed ? 0 : 1;
                disposed = true;
            }
        }

        private Task<T> Run<T>(Func<T> work)
        {
            lock (server.gate)
            {
                if (disposed || Gone || !Connected)
                {
                    return Task.FromException<T>(new RemoteFailure(RemoteFailureKind.Dropped, "The session is not open"));
                }
                try
                {
                    return Task.FromResult(work());
                }
                catch (RemoteFailure failed)
                {
                    return Task.FromException<T>(failed);
                }
            }
        }

        private Task Run(Action work) => Run(() =>
        {
            work();
            return true;
        });
    }

    /// <summary>Waits at the gate, if one is shut, then counts the piece; the link drops where it was told to after some.</summary>
    private async Task AtPieceAsync(FakeLink link, CancellationToken cancel)
    {
        Task? wait;
        lock (gate)
        {
            if (link.Gone || !link.Connected)
            {
                throw new RemoteFailure(RemoteFailureKind.Dropped, "The session is not open");
            }
            wait = pieceGate?.Task;
            if (wait is not null)
            {
                PieceWaiting = true;
            }
        }
        if (wait is not null)
        {
            try
            {
                await wait.WaitAsync(cancel);
            }
            finally
            {
                lock (gate)
                {
                    PieceWaiting = false;
                }
            }
        }
        lock (gate)
        {
            if (link.Gone)
            {
                throw new RemoteFailure(RemoteFailureKind.Dropped, "The session is not open");
            }
            if (dropAfterPieces is { } left)
            {
                if (left <= 0)
                {
                    dropAfterPieces = null;
                    throw DropFrom(link);
                }
                dropAfterPieces = left - 1;
            }
            Pieces++;
        }
    }

    private sealed class FakeFile(FakeServer server, FakeLink link, string path, Node node, RemoteOpen mode) : IRemoteFile
    {
        private int offset;

        public long Length { get; } = mode == RemoteOpen.Read ? node.Bytes.Length : 0;

        public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancel = default)
        {
            await server.AtPieceAsync(link, cancel);
            lock (server.gate)
            {
                int count = Math.Min(buffer.Length, Math.Max(0, node.Bytes.Length - offset));
                node.Bytes.AsSpan(offset, count).CopyTo(buffer.Span);
                if (count > 0 && offset == 0 && node.BadNextRead)
                {
                    node.BadNextRead = false;
                    buffer.Span[0] ^= 1;
                }
                offset += count;
                return count;
            }
        }

        public async ValueTask WriteAsync(ReadOnlyMemory<byte> bytes, CancellationToken cancel = default)
        {
            await server.AtPieceAsync(link, cancel);
            lock (server.gate)
            {
                server.Writes++;
                node.Bytes = [.. node.Bytes.AsSpan(0, Math.Min(offset, node.Bytes.Length)), .. bytes.Span];
                node.Lengths.Add(node.Bytes.Length);
                node.Modified = node.Modified.AddSeconds(5);
                offset += bytes.Length;
                server.ArmBadRead(path, node);
            }
        }

        public ValueTask DisposeAsync()
        {
            lock (server.gate)
            {
                server.Record((mode == RemoteOpen.Read ? "close-read " : "close-write ") + path);
            }
            return ValueTask.CompletedTask;
        }
    }

    private void ArmBadRead(string path, Node node)
    {
        if (badReads.FirstOrDefault(accepts => accepts(path)) is { } hit)
        {
            badReads.Remove(hit);
            node.BadNextRead = true;
        }
    }

    /// <summary>The link drops in the middle of an operation: its failure, with the drop raised after the lock is let go.</summary>
    private RemoteFailure DropFrom(FakeLink link)
    {
        link.Gone = true;
        Task.Run(link.RaiseDropped);
        return new RemoteFailure(RemoteFailureKind.Dropped, "Connection reset by peer");
    }
}

/// <summary>How a <see cref="FakeServer"/>'s sudo answers.</summary>
public enum FakeSudoKind
{
    /// <summary>There is no sudo on the server.</summary>
    None,

    /// <summary>This login is not in the sudoers file.</summary>
    NotAllowed,

    /// <summary>This login may use sudo and is never asked for a password.</summary>
    NoPassword,

    /// <summary>This login may use sudo with one password.</summary>
    Password,

    /// <summary>Sudo wants a terminal (<c>requiretty</c>).</summary>
    NeedsTty,
}

/// <summary>What sudo does on a <see cref="FakeServer"/>: a kind, for a password its text, and whether it answers in the words
/// of sudo-rs (Ubuntu 26.04's) or of the classic sudo.</summary>
public sealed record FakeSudo(FakeSudoKind Kind, string? Text = null, bool Rust = false)
{
    public static FakeSudo None { get; } = new(FakeSudoKind.None);

    public static FakeSudo NotAllowed { get; } = new(FakeSudoKind.NotAllowed);

    public static FakeSudo NoPassword { get; } = new(FakeSudoKind.NoPassword);

    public static FakeSudo NeedsTty { get; } = new(FakeSudoKind.NeedsTty);

    public static FakeSudo WithPassword(string text) => new(FakeSudoKind.Password, text);
}

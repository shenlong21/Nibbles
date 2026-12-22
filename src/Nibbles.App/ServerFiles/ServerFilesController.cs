using System.Security.Cryptography;
using System.Text;
using Avalonia.Threading;
using Nibbles.Core.Remote;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Remote;
using Passenger.Core;

namespace Nibbles.App.ServerFiles;

/// <summary>What the status bar says of the session of the tab in front.</summary>
/// <param name="Text">The words.</param>
/// <param name="Tip">The tip: the reason where the session is not connected.</param>
/// <param name="Working">Whether the login is going on.</param>
/// <param name="CanReconnect">Whether a click logs in again.</param>
internal sealed record ServerStatus(string Text, string Tip, bool Working, bool CanReconnect);

/// <summary>
/// The window's servers: their pages and the files opened from them. Every page and remote file of one connection shares one
/// session (<see cref="RemoteSessions"/>), so listing, opening and saving make no new login, and it closes with the last of
/// them. Nothing here logs in again by itself: the first use and Reconnect alone do. A remote file is an
/// <see cref="EditorTab"/> that is never written by itself: it is saved here, safely (<see cref="SafeSave"/>), when asked,
/// and nothing of it is kept on this computer.
/// </summary>
internal sealed partial class ServerFilesController(IServerFilesHost host)
{
    private readonly Dictionary<Guid, PageState> pages = [];
    private readonly Dictionary<EditorTab, FileState> files = [];
    private readonly List<Leftover> leftovers = [];
    private readonly HashSet<string> opening = new(StringComparer.Ordinal);
    private RemoteSessions? sessions;
    private IRemoteLinks links = new SshNetLinks();

    /// <summary>What the logins are made over; a test gives its fake server here, before the first login.</summary>
    internal IRemoteLinks Links
    {
        get => links;
        set
        {
            sessions?.Dispose();
            sessions = null;
            links = value;
        }
    }

    /// <summary>The servers trusted already; null is the user's own <c>known_hosts</c>. A test gives a file of its own.</summary>
    internal KnownHosts? Hosts { get; set; }

    /// <summary>Gives a connection's saved password or passphrase; a test gives its own.</summary>
    internal Func<Connection, Task<string>> Reveal { get; set; } = Secrets.RevealAsync;

    /// <summary>Asks the person for what only they can say (a code, a passphrase not saved): the connection's name and the
    /// server's prompt; null where they give up. A test answers here.</summary>
    internal Func<string, string, Task<string?>>? SecretAnswer { get; set; }

    /// <summary>Asks whether to trust a server not seen before; a test answers here.</summary>
    internal Func<HostKeyQuestion, Task<bool>>? TrustAnswer { get; set; }

    /// <summary>Asks a question with answers to choose from (the title, the question, the answers), null where cancelled; a
    /// test answers here.</summary>
    internal Func<string, string, IReadOnlyList<string>, Task<string?>>? ChoiceAnswer { get; set; }

    /// <summary>Asks whether to go on (the title, the question, the action's words); a test answers here.</summary>
    internal Func<string, string, string, Task<bool>>? ConfirmAnswer { get; set; }

    /// <summary>The pages open, one a connection.</summary>
    public IReadOnlyList<ServerPage> Pages => [.. pages.Values.Select(state => state.Page)];

    /// <summary>The remote files open.</summary>
    public IReadOnlyList<EditorTab> Files => [.. files.Keys];

    /// <summary>How many sessions are open, which the tests count.</summary>
    public int Sessions => pages.Values.Select(state => state.Hold.Session).Concat(files.Values.Select(file => file.Hold.Session)).Distinct().Count();

    /// <summary>Whether a remote file holds edits not written to the server.</summary>
    public bool HasUnsaved => files.Keys.Any(tab => tab.Dirty);

    /// <summary>The backups and temporary files a save left on the servers, until they are restored or let go.</summary>
    internal IReadOnlyList<string> LeftBehind => [.. leftovers.Select(left => left.Path)];

    // ---- pages ----

    /// <summary>Opens the connection's page, or brings its page forward: one page a connection.</summary>
    public void Explore(Connection connection)
    {
        if (pages.TryGetValue(connection.Id, out PageState? open))
        {
            host.Show(open.Page);
            return;
        }
        ServerPage page = new(connection);
        PageState state = new(page, Acquire(connection));
        pages[connection.Id] = state;
        page.FolderRequested += typed => Go(state, RemotePath.Expand(typed, state.Hold.Session.Home, page.Folder));
        page.UpRequested += () => Up(state);
        page.RefreshRequested += () => Refresh(state);
        page.OpenRequested += entry => OpenEntry(state, entry);
        WireChanges(state);
        WireTransfers(state);
        WireModes(state);
        host.Show(page);
        host.ShowStatus();
        Observe(StartAsync(state));
    }

    /// <summary>A page left the tab bar: its hold on the session is let go.</summary>
    public void Closed(ServerPage page)
    {
        if (pages.TryGetValue(page.Connection.Id, out PageState? state) && ReferenceEquals(state.Page, page))
        {
            pages.Remove(page.Connection.Id);
            state.Version++;
            Release(state.Hold);
        }
    }

    /// <summary>A remote file left the tab bar: its hold on the session is let go.</summary>
    public void Closed(EditorTab tab)
    {
        if (files.Remove(tab, out FileState? file))
        {
            Release(file.Hold);
            host.ShowStatus();
        }
    }

    /// <summary>Whether a page is in front, which Refresh needs.</summary>
    public bool CanRefresh => host.Front is ServerPage;

    public bool CanGoBack => host.Front is ServerPage { Trail.CanGoBack: true };

    public bool CanGoForward => host.Front is ServerPage { Trail.CanGoForward: true };

    /// <summary>The page in front lists its folder again.</summary>
    public void RefreshFront()
    {
        if (host.Front is ServerPage page && pages.TryGetValue(page.Connection.Id, out PageState? state))
        {
            Refresh(state);
        }
    }

    /// <summary>The page in front lists the folder above.</summary>
    public void UpFront()
    {
        if (host.Front is ServerPage page && pages.TryGetValue(page.Connection.Id, out PageState? state))
        {
            Up(state);
        }
    }

    /// <summary>The page in front puts the typed path's field in the crumbs' place.</summary>
    public void TypePathFront() => (host.Front as ServerPage)?.TypePath();

    public void Back()
    {
        if (host.Front is ServerPage { Trail: var trail } page && trail.Back(out string path) && pages.TryGetValue(page.Connection.Id, out PageState? state))
        {
            Observe(ListAsync(state, path, visit: false));
        }
    }

    public void Forward()
    {
        if (host.Front is ServerPage { Trail: var trail } page && trail.Forward(out string path) && pages.TryGetValue(page.Connection.Id, out PageState? state))
        {
            Observe(ListAsync(state, path, visit: false));
        }
    }

    private void Up(PageState state)
    {
        string above = RemotePath.Parent(state.Page.Folder);
        if (above != state.Page.Folder)
        {
            Go(state, above);
        }
    }

    private void Refresh(PageState state) => Observe(ListAsync(state, state.Page.Folder, visit: false, keep: state.Page.ChosenNames));

    private void Go(PageState state, string path) => Observe(ListAsync(state, path, visit: true));

    private async Task StartAsync(PageState state)
    {
        RemoteSession session = state.Hold.Session;
        state.Page.ShowConnecting(ServerFilesWords.Connecting(session.Connection.Address));
        await session.Ready;
        if (session.State != RemoteState.Connected)
        {
            ShowProblem(state);
            return;
        }
        await ListAsync(state, session.Home, visit: true);
    }

    private async Task ListAsync(PageState state, string path, bool visit, IReadOnlyCollection<string>? keep = null)
    {
        ServerPage page = state.Page;
        RemoteSession session = state.Hold.Session;
        int version = ++state.Version;
        if (visit)
        {
            page.Trail.Visit(path);
        }
        try
        {
            IReadOnlyList<RemoteEntry> entries = await session.RunAsync(link => link.ListAsync(path));
            UserNames names = await NamesAsync(session);
            if (version != state.Version)
            {
                return;
            }
            IReadOnlyList<RemoteEntry> sorted = RemoteListing.Sorted(entries);
            page.Login = names.Login(session.Connection.User);
            page.ShowFolder(path, sorted, RemoteListing.Lines(sorted, names, DateTimeOffset.Now), keep);
            ShowBackup(state);
        }
        catch (RemoteFailure failed)
        {
            if (version != state.Version)
            {
                return;
            }
            if (session.State == RemoteState.Disconnected)
            {
                page.ShowNote(path, ProblemWords(session), ProblemLink(session), ProblemAction(state));
            }
            else
            {
                page.ShowNote(path, failed.Message);
            }
        }
    }

    /// <summary>Says on the page why the session is not connected, with the link that may help.</summary>
    private void ShowProblem(PageState state)
    {
        RemoteSession session = state.Hold.Session;
        state.Page.ShowNote(state.Page.Folder, ProblemWords(session), ProblemLink(session), ProblemAction(state));
    }

    private static string ProblemWords(RemoteSession session) =>
        session.Failure?.Kind == RemoteFailureKind.NoSftp ? ServerFilesWords.NoSftp : session.Failure?.Message ?? ServerFilesWords.Disconnected(session.Connection.Address);

    private static string ProblemLink(RemoteSession session) => session.Failure?.Kind switch
    {
        RemoteFailureKind.NoSftp => ServerFilesWords.TerminalLink,
        RemoteFailureKind.Dropped => ServerFilesWords.ReconnectLink,
        _ => ServerFilesWords.TryAgainLink,
    };

    private Action ProblemAction(PageState state) => state.Hold.Session.Failure?.Kind == RemoteFailureKind.NoSftp
        ? () => host.Connect(state.Hold.Session.Connection)
        : () => Reconnect(state.Hold.Session.Connection);

    private void OpenEntry(PageState state, RemoteEntry entry)
    {
        if (entry.OpensAsFolder)
        {
            Go(state, entry.FullPath);
        }
        else
        {
            Observe(OpenFileAsync(state.Page.Connection, entry));
        }
    }

    // ---- the session ----

    private Hold Acquire(Connection connection)
    {
        sessions ??= new RemoteSessions(links, LoginAsync);
        Hold hold = new(sessions.Acquire(connection));
        hold.Changed = () => Dispatcher.UIThread.Post(() => OnChanged(hold.Session.Connection));
        hold.Session.Changed += hold.Changed;
        return hold;
    }

    private void Release(Hold hold)
    {
        hold.Session.Changed -= hold.Changed;
        sessions?.Release(hold.Session);
    }

    /// <summary>Lets every session go, as the window closes.</summary>
    public void Shutdown()
    {
        sessions?.Dispose();
        sessions = null;
    }

    private async Task<RemoteLogin?> LoginAsync(Connection connection)
    {
        string? secret = null;
        if (connection.HasSavedSecret)
        {
            try
            {
                secret = await Reveal(connection);
            }
            catch (CryptographicException failed)
            {
                throw new RemoteFailure(RemoteFailureKind.Refused, $"{failed.Message} Edit the connection and enter it again.", failed);
            }
        }
        return new RemoteLogin(connection, secret,
            prompt => Dispatcher.UIThread.InvokeAsync(() => AskSecretAsync(connection.Name, SudoLoginIn(connection) ? ServerFilesWords.ForSudoLogin(prompt) : prompt)),
            question => Dispatcher.UIThread.InvokeAsync(() => TrustAsync(connection, question)),
            Hosts ?? KnownHosts.ForUser(), RemoteTiming.KeepAlive);
    }

    private Task<string?> AskSecretAsync(string name, string prompt) =>
        SecretAnswer?.Invoke(name, prompt) ?? Dialogs.AskSecretAsync(host.Owner, name, prompt);

    private Task<bool> TrustAsync(Connection connection, HostKeyQuestion question) =>
        TrustAnswer?.Invoke(question)
        ?? Dialogs.ConfirmAsync(host.Owner, ServerFilesWords.UnknownHostTitle(connection.Name),
            ServerFilesWords.UnknownHost(question.Host, question.Type, question.Fingerprint), ServerFilesWords.Trust);

    private Task<string?> ChooseAsync(string title, string question, IReadOnlyList<string> answers) =>
        ChoiceAnswer?.Invoke(title, question, answers) ?? Dialogs.ChooseAsync(host.Owner, title, question, answers);

    /// <summary>The session changed (on whatever thread it did, brought to the window's): the status bar says it, and a page
    /// whose session is gone says so.</summary>
    private void OnChanged(Connection connection)
    {
        if (pages.TryGetValue(connection.Id, out PageState? state) && state.Hold.Session.State == RemoteState.Disconnected)
        {
            ShowProblem(state);
        }
        host.ShowStatus();
    }

    /// <summary>Logs in to a server again, after a failed login or a drop: one login. The page lists its folder again, and
    /// what a save left behind is dealt with.</summary>
    public void Reconnect(Connection connection) => Observe(ReconnectAsync(connection));

    /// <summary>Logs in again the session of the tab in front, where it is disconnected.</summary>
    public void ReconnectFront()
    {
        if (ConnectionOf(host.Front) is { } connection)
        {
            Reconnect(connection);
        }
    }

    /// <summary>Whether the tab in front belongs to a server whose session is disconnected.</summary>
    public bool CanReconnect => Status(host.Front)?.CanReconnect == true;

    private async Task ReconnectAsync(Connection connection)
    {
        if (sessions?.Find(connection.Id) is not { State: RemoteState.Disconnected } session)
        {
            return;
        }
        pages.TryGetValue(connection.Id, out PageState? state);
        state?.Page.ShowConnecting(ServerFilesWords.Connecting(connection.Address));
        Task ready = session.ReconnectAsync();
        host.ShowStatus();
        await ready;
        if (session.State != RemoteState.Connected)
        {
            if (state is not null)
            {
                ShowProblem(state);
            }
            host.ShowStatus();
            return;
        }
        await RemoveLeftTemporariesAsync(session);
        if (state is not null)
        {
            await ListAsync(state, state.Page.Folder, visit: false);
        }
        ShowBackup(connection.Id);
        host.ShowStatus();
    }

    private async Task RemoveLeftTemporariesAsync(RemoteSession session)
    {
        foreach (Leftover left in leftovers.Where(left => !left.IsBackup && left.Connection.Id == session.Connection.Id).ToList())
        {
            try
            {
                await session.RunAsync(link => SafeSave.DeleteLeftAsync(link, left.Path));
                leftovers.Remove(left);
            }
            catch (RemoteFailure)
            {
                // It stays named, and the next Reconnect tries again.
            }
        }
    }

    /// <summary>What the status bar says of the tab in front: its session; null where the tab is no server's.</summary>
    public ServerStatus? Status(ITab? tab)
    {
        if (ConnectionOf(tab) is not { } connection || sessions?.Find(connection.Id) is not { } session)
        {
            return null;
        }
        string address = connection.Address;
        return session.State switch
        {
            RemoteState.Connecting => new ServerStatus(ServerFilesWords.Connecting(address), ServerFilesWords.Tip(address, null), true, false),
            RemoteState.Connected => new ServerStatus(ServerFilesWords.Connected(address), ServerFilesWords.Tip(address, null), false, false),
            _ => new ServerStatus(ServerFilesWords.Disconnected(address), ServerFilesWords.Tip(address, session.Failure?.Message), false, true),
        };
    }

    /// <summary>The connection a page or a remote file belongs to; null for any other tab.</summary>
    internal Connection? ConnectionOf(ITab? tab) => tab switch
    {
        ServerPage page => page.Connection,
        EditorTab editor when files.TryGetValue(editor, out FileState? file) => file.Connection,
        _ => null,
    };

    private static async Task<UserNames> NamesAsync(RemoteSession session)
    {
        try
        {
            return await session.NamesAsync();
        }
        catch (RemoteFailure)
        {
            return UserNames.None;
        }
    }

    // ---- files ----

    /// <summary>The path of a remote file on its server (<c>/etc/nginx/nginx.conf</c>), or null for a tab that is not one.</summary>
    public string? RemotePathOf(ITab? tab) => tab is EditorTab editor && files.TryGetValue(editor, out FileState? file) ? file.Path : null;

    /// <summary>Whether the remote file of the tab is being saved now; the tests wait on it.</summary>
    internal bool Saving(EditorTab tab) => files.TryGetValue(tab, out FileState? file) && file.Saving;

    private async Task OpenFileAsync(Connection connection, RemoteEntry entry)
    {
        string key = ServerFilesWords.Key(connection, entry.FullPath);
        if (files.Keys.FirstOrDefault(tab => tab.Path == key) is { } open)
        {
            host.Show(open);
            return;
        }
        if (!opening.Add(key))
        {
            return;
        }
        Hold hold = Acquire(connection);
        EditorTab? tab = null;
        try
        {
            RemoteSession session = hold.Session;
            RemoteEntry stat = await session.RunAsync(link => link.StatAsync(entry.FullPath, follow: true));
            // Before anything is read: a file is read whole into memory, so it has a limit a local one has not.
            if (stat.Size > RemoteLimits.LargestFile)
            {
                host.Say(ServerFilesWords.TooLarge(entry.Name, stat.Size));
                return;
            }
            byte[] bytes = await session.RunAsync(link => link.ReadAsync(entry.FullPath, RemoteLimits.LargestFile));
            (Encoding encoding, string text) = TextFile.Read(bytes);
            tab = EditorTab.OpenRemote(entry.Name, key, ServerFilesWords.TabTitle(entry.Name, connection.Address), text, encoding, host.FontSize);
            files[tab] = new FileState(hold, connection, entry.FullPath, stat.Modified, stat.Size);
            host.Configure(tab);
            host.Show(tab);
            host.ShowStatus();
        }
        catch (RemoteFailure failed)
        {
            host.Say(ServerFilesWords.CouldNotOpen(entry.Name, failed.Message));
        }
        catch (InvalidDataException failed)
        {
            host.Say(ServerFilesWords.CouldNotOpen(entry.Name, failed.Message));
        }
        finally
        {
            opening.Remove(key);
            if (tab is null)
            {
                Release(hold);
            }
        }
    }

    /// <summary>Saves a remote file when asked: safely, through the session it was opened by. A file changed on the server
    /// since it was opened asks first. Nothing here is autosaved.</summary>
    public Task SaveAsync(EditorTab tab) => SaveAsync(tab, withSudo: false);

    /// <summary>Saves a remote file; with sudo where the person asked for it (<paramref name="withSudo"/>) or the tab saved with
    /// sudo before.</summary>
    private async Task SaveAsync(EditorTab tab, bool withSudo)
    {
        if (files.TryGetValue(tab, out FileState? gone) && gone.Gone)
        {
            tab.Refuse(ServerFilesWords.Gone(tab.Name, gone.Connection.Address));
            return;
        }
        if (!files.TryGetValue(tab, out FileState? file) || file.Saving || !tab.Dirty)
        {
            return;
        }
        file.Saving = true;
        try
        {
            await SaveFileAsync(tab, file, withSudo || file.Sudo);
        }
        finally
        {
            file.Saving = false;
        }
    }

    /// <summary>Saves every changed remote file, as Save All does.</summary>
    public void SaveAll()
    {
        foreach (EditorTab tab in files.Keys.Where(tab => tab.Dirty).ToList())
        {
            Observe(SaveAsync(tab));
        }
    }

    private async Task SaveFileAsync(EditorTab tab, FileState file, bool sudo)
    {
        string name = tab.Name;
        string address = file.Connection.Address;
        byte[] bytes;
        try
        {
            bytes = tab.Encoded();
        }
        catch (EncoderFallbackException)
        {
            tab.Refuse(ServerFilesWords.NoUnicode(tab.EncodingName));
            return;
        }
        catch (InvalidOperationException)
        {
            tab.Refuse(ServerFilesWords.InPieces);
            return;
        }
        string text = tab.Editor.Text;
        RemoteSession session = file.Hold.Session;
        try
        {
            RemoteEntry now = await session.RunAsync(link => link.StatAsync(file.Path, follow: true));
            if (now.Modified != file.Modified || now.Size != file.Size)
            {
                string? answer = await ChooseAsync(ServerFilesWords.ChangedTitle, ServerFilesWords.Changed(name, address),
                    [ServerFilesWords.Overwrite, ServerFilesWords.ReloadFromServer]);
                if (answer == ServerFilesWords.ReloadFromServer)
                {
                    await ReloadAsync(tab, file);
                    return;
                }
                if (answer != ServerFilesWords.Overwrite)
                {
                    return;
                }
            }
            UserNames names = await NamesAsync(session);
            SaveOutcome outcome = sudo
                ? await PutWithSudoAsync(file, bytes, (now.Modified, now.Size))
                : await session.RunAsync(link => SafeSave.SaveAsync(link, file.Path, bytes, names));
            // What was typed while it was written is not saved: the tab stays changed.
            if (tab.Editor.Text == text)
            {
                tab.MarkSaved();
            }
            await StampAsync(session, file);
            if (outcome.Sudo)
            {
                file.Sudo = true;
                host.Say(ServerFilesWords.SavedWithSudo(name, outcome.Left, address));
                host.ShowStatus();
                return;
            }
            host.Say(outcome.Swapped ? ServerFilesWords.Saved(name) : ServerFilesWords.SavedInPlace(name, outcome, address, RemotePath.Parent(file.Path)));
        }
        catch (SaveFailure failed)
        {
            if (failed.Backup is { } backup)
            {
                leftovers.Add(new Leftover(file.Connection, true, backup, file.Path, failed.Sudo));
            }
            if (failed.Temporary is { } temporary)
            {
                leftovers.Add(new Leftover(file.Connection, false, temporary, file.Path, false));
            }
            // The server refused the write itself: sudo may be asked for it, and nothing was written with it until it is.
            file.SudoOffered |= failed.WriteRefused;
            tab.Refuse(failed switch
            {
                SudoFailure refusal => ServerFilesWords.SudoRefused(refusal, name, address),
                { Kind: RemoteFailureKind.Dropped } => ServerFilesWords.Dropped(name, address, failed.Temporary, failed.Backup),
                { Kind: RemoteFailureKind.Mismatch, DiffersAt: { } at } => ServerFilesWords.Differs(name, at, failed.Backup),
                { Kind: RemoteFailureKind.Denied } => ServerFilesWords.Denied(name, address, file.Path),
                _ => ServerFilesWords.NotSaved(failed.Message, failed.Backup),
            });
        }
        catch (RemoteFailure failed)
        {
            tab.Refuse(failed.Kind switch
            {
                RemoteFailureKind.Denied => ServerFilesWords.Denied(name, address),
                RemoteFailureKind.Dropped => ServerFilesWords.Dropped(name, address, null, null),
                _ => ServerFilesWords.NotSaved(failed.Message, null),
            });
        }
    }

    private static async Task StampAsync(RemoteSession session, FileState file)
    {
        try
        {
            RemoteEntry stat = await session.RunAsync(link => link.StatAsync(file.Path, follow: true));
            file.Modified = stat.Modified;
            file.Size = stat.Size;
        }
        catch (RemoteFailure)
        {
            // The next save looks again; a stamp that is wrong only asks once more.
        }
    }

    /// <summary>Reads the file again from the server into its tab, the edits dropped.</summary>
    public void Reload(EditorTab tab)
    {
        if (files.TryGetValue(tab, out FileState? file))
        {
            Observe(ReloadAsync(tab, file));
        }
    }

    /// <summary>Reads the file again from the server as <paramref name="encoding"/> (Reopen as); edits not yet saved stop it.</summary>
    public void Reopen(EditorTab tab, Encoding encoding)
    {
        if (!files.TryGetValue(tab, out FileState? file))
        {
            return;
        }
        if (tab.Dirty)
        {
            host.Say(ServerFilesWords.SaveFirst(tab.Name));
            return;
        }
        Observe(ReloadAsync(tab, file, encoding));
    }

    private async Task ReloadAsync(EditorTab tab, FileState file, Encoding? named = null)
    {
        RemoteSession session = file.Hold.Session;
        try
        {
            RemoteEntry stat = await session.RunAsync(link => link.StatAsync(file.Path, follow: true));
            if (stat.Size > RemoteLimits.LargestFile)
            {
                tab.Refuse(ServerFilesWords.TooLarge(tab.Name, stat.Size));
                return;
            }
            byte[] bytes = await session.RunAsync(link => link.ReadAsync(file.Path, RemoteLimits.LargestFile));
            (Encoding encoding, string text) = TextFile.Read(bytes, named);
            tab.Replace(text, encoding);
            file.Modified = stat.Modified;
            file.Size = stat.Size;
            host.Say(ServerFilesWords.ReadAgain(tab.Name));
        }
        catch (RemoteFailure failed)
        {
            tab.Refuse(failed.Message);
        }
        catch (InvalidDataException failed)
        {
            tab.Refuse(failed.Message);
        }
    }

    /// <summary>Whether a remote tab may close: one with edits asks to save them first (Save, Don't Save or Cancel).</summary>
    public async Task<bool> MayCloseAsync(EditorTab tab)
    {
        if (!tab.Dirty)
        {
            return true;
        }
        string? answer = await ChooseAsync(ServerFilesWords.CloseTitle, ServerFilesWords.CloseQuestion(tab.Name),
            [ServerFilesWords.Save, ServerFilesWords.DontSave]);
        if (answer == ServerFilesWords.Save)
        {
            await SaveAsync(tab);
            return !tab.Dirty;
        }
        if (answer == ServerFilesWords.DontSave)
        {
            tab.Abandon();
            return true;
        }
        return false;
    }

    /// <summary>Asks, for each remote file with edits, whether to save it before the window or the folder is left; false where
    /// the person gave up.</summary>
    public async Task<bool> ConfirmLeaveAsync()
    {
        foreach (EditorTab tab in files.Keys.Where(tab => tab.Dirty).ToList())
        {
            if (!await MayCloseAsync(tab))
            {
                return false;
            }
        }
        return true;
    }

    // ---- what a failed save left behind ----

    /// <summary>The buttons over a remote tab that was refused: save again, read it again, and put the backup back where one
    /// was left.</summary>
    public (string Label, Action Do)[] Choices(EditorTab tab)
    {
        if (files.TryGetValue(tab, out FileState? deleted) && deleted.Gone)
        {
            return [(ServerFilesWords.Close, () => host.Close(tab))];
        }
        List<(string, Action)> choices = [(ServerFilesWords.SaveAgain, () => Observe(SaveAsync(tab))), (ServerFilesWords.ReloadFromServer, () => Reload(tab))];
        if (files.TryGetValue(tab, out FileState? offered) && offered is { SudoOffered: true, Sudo: false })
        {
            choices.Insert(0, (ServerFilesWords.SaveWithSudo, () => Observe(SaveAsync(tab, withSudo: true))));
        }
        if (files.TryGetValue(tab, out FileState? file)
            && leftovers.FirstOrDefault(left => left.IsBackup && left.Connection.Id == file.Connection.Id && left.File == file.Path) is { } backup)
        {
            choices.Add((ServerFilesWords.Restore, () => Observe(RestoreAsync(backup, reload: true))));
        }
        return [.. choices];
    }

    private void ShowBackup(PageState state) => ShowBackup(state.Page.Connection.Id);

    private void ShowBackup(Guid connection)
    {
        if (!pages.TryGetValue(connection, out PageState? state))
        {
            return;
        }
        Leftover? backup = state.Hold.Session.State == RemoteState.Connected
            ? leftovers.FirstOrDefault(left => left.IsBackup && left.Connection.Id == connection)
            : null;
        if (backup is null)
        {
            state.Page.ShowBanner(null);
            return;
        }
        state.Page.ShowBanner(ServerFilesWords.UnfinishedSave(RemotePath.Name(backup.File), backup.Path),
            (ServerFilesWords.Restore, () => Observe(RestoreAsync(backup, reload: false))),
            (ServerFilesWords.KeepBackup, () =>
            {
                leftovers.Remove(backup);
                host.Say(ServerFilesWords.Kept(backup.Path));
                ShowBackup(connection);
            }),
            (ServerFilesWords.DeleteBackup, () => Observe(DeleteBackupAsync(backup))));
    }

    private async Task RestoreAsync(Leftover backup, bool reload)
    {
        if (sessions?.Find(backup.Connection.Id) is not { State: RemoteState.Connected } session)
        {
            host.Say(ServerFilesWords.Disconnected(backup.Connection.Address));
            return;
        }
        try
        {
            if (backup.Sudo)
            {
                await RestoreWithSudoAsync(session, backup);
            }
            else
            {
                await session.RunAsync(link => SafeSave.RestoreAsync(link, backup.File, backup.Path));
            }
        }
        catch (RemoteFailure failed)
        {
            host.Say(failed is SudoFailure refusal ? ServerFilesWords.SudoRefused(refusal, RemotePath.Name(backup.File), backup.Connection.Address) : failed.Message);
            return;
        }
        leftovers.Remove(backup);
        if (files.FirstOrDefault(pair => pair.Value.Connection.Id == backup.Connection.Id && pair.Value.Path == backup.File) is { Key: { } tab, Value: { } file })
        {
            // The file is as it was before the save: the tab reads it again where its edits are not the reason it stays.
            if (reload || !tab.Dirty)
            {
                await ReloadAsync(tab, file);
            }
        }
        host.Say(ServerFilesWords.Restored(RemotePath.Name(backup.File)));
        ShowBackup(backup.Connection.Id);
    }

    private async Task DeleteBackupAsync(Leftover backup)
    {
        if (sessions?.Find(backup.Connection.Id) is { State: RemoteState.Connected } session)
        {
            try
            {
                if (backup.Sudo)
                {
                    await RemoveWithSudoAsync(session, backup);
                }
                else
                {
                    await session.RunAsync(link => SafeSave.DeleteLeftAsync(link, backup.Path));
                }
            }
            catch (SudoFailure refusal)
            {
                host.Say(ServerFilesWords.SudoRefused(refusal, RemotePath.Name(backup.File), backup.Connection.Address));
                return;
            }
        }
        leftovers.Remove(backup);
        ShowBackup(backup.Connection.Id);
    }

    /// <summary>Observes work no one waits for: a fault in it is reported, never lost.</summary>
    private static void Observe(Task work) => UnawaitedWork.Observe(work);

    private sealed class PageState(ServerPage page, Hold hold)
    {
        public ServerPage Page { get; } = page;

        public Hold Hold { get; } = hold;

        /// <summary>Counts the listings asked for, so that one that comes back late does not draw over a newer.</summary>
        public int Version { get; set; }
    }

    /// <summary>One holder of a session: a page, or a remote file.</summary>
    private sealed class Hold(RemoteSession session)
    {
        public RemoteSession Session { get; } = session;

        public Action Changed { get; set; } = static () => { };
    }

    private sealed class FileState(Hold hold, Connection connection, string path, DateTimeOffset modified, long size)
    {
        public Hold Hold { get; } = hold;

        public Connection Connection { get; } = connection;

        /// <summary>Where the file is on the server: it follows a rename or a move.</summary>
        public string Path { get; set; } = path;

        /// <summary>When the file was last written, and its length, as they stood when it was read or last saved: a change since
        /// is another's.</summary>
        public DateTimeOffset Modified { get; set; } = modified;

        public long Size { get; set; } = size;

        public bool Saving { get; set; }

        /// <summary>Whether the tab saved with sudo: its later saves do, while it is open.</summary>
        public bool Sudo { get; set; }

        /// <summary>Whether a save was refused for permission or sudo was asked for: Save with sudo… is offered.</summary>
        public bool SudoOffered { get; set; }

        /// <summary>Whether the file was deleted from the server: its tab keeps the text and is only to be closed.</summary>
        public bool Gone { get; set; }
    }

    /// <summary>A file a save or a transfer left on a server. <paramref name="Sudo"/>: it is owned by root, so it is restored and
    /// removed through sudo.</summary>
    private sealed record Leftover(Connection Connection, bool IsBackup, string Path, string File, bool Sudo = false);
}

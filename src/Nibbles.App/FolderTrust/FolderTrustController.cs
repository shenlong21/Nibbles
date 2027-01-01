using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Threading;
using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;
using Nibbles.Core.Trust;
using Nibbles.Editor;
using Nibbles.Editor.LanguageServers;
using Passenger.Core;

namespace Nibbles.App.FolderTrust;

/// <summary>The question whether a folder is trusted, for all the windows: which folder is asked about, in which window and
/// when, and what follows an answer. One a process, used on the UI thread only; the disk is read off it.</summary>
internal sealed class FolderTrustController
{
    private readonly TrustedFolders trust;

    /// <summary>The windows there are, each with what it is looking up, one thing after another: a window's folder is asked
    /// about before a file's from elsewhere.</summary>
    private readonly Dictionary<IFolderTrustHost, Task> windows = [];

    /// <summary>What waits to be asked, in the order it came to matter.</summary>
    private readonly List<Want> wants = [];

    /// <summary>The questions on show, one a folder that is answered for.</summary>
    private readonly List<Shown> shown = [];

    /// <summary>What was put off, and in which windows: not asked there again until the folder is next opened.</summary>
    private readonly List<(string Covers, IFolderTrustHost Host)> putOff = [];

    /// <summary>The tabs that were open as trust was taken from them: they are not asked about.</summary>
    private readonly ConditionalWeakTable<EditorTab, object> quiet = [];

    /// <summary>The servers that waited for trust and have been looked into, each with the folder an answer would cover:
    /// only then is it known whether a question is coming. Null where none can be asked.</summary>
    private readonly ConditionalWeakTable<LspDocument, string?> lookedInto = [];

    /// <summary>The change after which a tab was last started again, so that one change starts a tab once and no
    /// more.</summary>
    private readonly ConditionalWeakTable<EditorTab, object> restarted = [];

    private object change = new();
    private TrustAnswers answers;
    private bool on = AppFeatures.FolderTrust.IsOn;

    /// <summary>How many changes are being followed: until what they settle is known, nothing more is shown.</summary>
    private int following;

    /// <summary>Which answers cover their folder alone; found once, off the window's thread, as it reads the disk.</summary>
    private readonly Task<Predicate<string>> alone;

    public FolderTrustController(TrustedFolders trust)
    {
        this.trust = trust;
        alone = Task.Run(trust.Alone);
        answers = trust.Answers;
        trust.Changed += Heard;
    }

    public void Add(IFolderTrustHost host) => windows[host] = Task.CompletedTask;

    /// <summary>Done once all that a window has been asked to look up is; a test waits for it.</summary>
    internal Task Looked(IFolderTrustHost host) => windows.GetValueOrDefault(host, Task.CompletedTask);

    /// <summary>A window has closed: nothing of it is asked about any more.</summary>
    public void Remove(IFolderTrustHost host)
    {
        windows.Remove(host);
        wants.RemoveAll(want => want.Host == host);
        putOff.RemoveAll(one => one.Host == host);
        Later(Pump);
    }

    /// <summary>A window has opened a folder: one in a repository is asked about, where there is a Git to run for it.</summary>
    public void Opened(IFolderTrustHost host, string folder) => Then(host, async () =>
    {
        GitLimits limits = host.GitLimits;
        // As the window holds it, which the question is dropped by once it holds another.
        string? at = host.Folder;
        (TrustLook look, bool git) = await Task.Run(() =>
        {
            TrustLook found = trust.Look(folder);
            return (found, found is { Grant: null, Answer: null, Place.Top: { } top } && Git.IsInstalled(folder, top, limits));
        });
        if (look.Place is not { } place || !windows.ContainsKey(host))
        {
            return;
        }
        host.FolderStands(folder, look.Grant is not null);
        // Opened again: what was put off is asked again.
        putOff.RemoveAll(one => Paths.Same(one.Covers, place.Covers));
        if (git)
        {
            Ask(host, place, () => host.Folder == at);
        }
    });

    /// <summary>A tab's server waits for trust: its folder is asked about, the window's first.</summary>
    public void Waits(IFolderTrustHost host, EditorTab tab) => Then(host, async () =>
    {
        string? folder = host.Folder;
        string file = tab.Path;
        // The first folder the server needs that has no grant; null where all have one.
        TrustLook? missing = await Task.Run(() => LspHub.NeededFor(folder, file).Select(trust.Look).FirstOrDefault(look => look.Grant is null));
        bool Still() => host.Folder == folder && tab.Language is { State: LspState.Untrusted } && host.Editors.Contains(tab);
        if (!windows.ContainsKey(host) || !Still())
        {
            return;
        }
        LspDocument server = tab.Language!;
        if (missing is null)
        {
            // Granted while the server was starting. Once for each change, or a server that stays so would be started for ever.
            if (!restarted.TryGetValue(tab, out object? after) || after != change)
            {
                restarted.AddOrUpdate(tab, change);
                host.RestartServer(tab);
            }
        }
        else
        {
            lookedInto.AddOrUpdate(server, missing.Place?.Covers);
            if (missing is { Answer: null, Place: { } place } && !quiet.TryGetValue(tab, out _))
            {
                Ask(host, place, Still);
            }
            host.ShowTrustNotice();
        }
    });

    /// <summary>Whether a tab's server waits for trust with no question about it on show or to come, so that a notice may
    /// say it waits.</summary>
    public bool WaitsUnasked(EditorTab tab) => following == 0 && tab.Language is { State: LspState.Untrusted } server
        && lookedInto.TryGetValue(server, out string? covers) && covers is not null
        && !shown.Any(one => Paths.Same(one.Covers, covers))
        && !wants.Any(want => Paths.Same(want.Place.Covers, covers) && want.Still());

    /// <summary>Asks because the person wants to: past an earlier no and past a "not now", over the window that asks. One
    /// question a folder as ever: one on show elsewhere comes here. With a file, the folder its server waits for is asked
    /// about; else the window's.</summary>
    /// <returns>Whether all that was asked for is trusted now, and the window is still there on the same folder.</returns>
    public async Task<bool> AskAsync(IFolderTrustHost host, string? file = null)
    {
        string? folder = host.Folder;
        if (folder is null && file is null)
        {
            return false;
        }
        return await AskAsync(host, () => file is null ? [folder!] : LspHub.NeededFor(folder, file), host.Owner);
    }

    /// <summary>Asks about folders a dialog of the window needs, each in turn over that dialog, until one is not
    /// trusted.</summary>
    /// <returns>Whether all are trusted now, and the window is still there on the same folder.</returns>
    public async Task<bool> AskForAsync(IFolderTrustHost host, IReadOnlyList<string> folders, Window over)
    {
        foreach (string folder in folders)
        {
            if (!await AskAsync(host, () => [folder], over))
            {
                return false;
            }
        }
        return true;
    }

    private async Task<bool> AskAsync(IFolderTrustHost host, Func<IEnumerable<string>> needed, Window over)
    {
        string? folder = host.Folder;
        bool Still() => windows.ContainsKey(host) && host.Folder == folder;
        // The first folder needed that has no grant, read off the window's thread.
        Task<TrustLook?> MissingAsync() => Task.Run(() => needed().Select(trust.Look).FirstOrDefault(look => look.Grant is null));
        TrustLook? missing = await MissingAsync();
        if (missing is not null)
        {
            if (!Still() || missing.Place is not { } place)
            {
                return false;
            }
            await ShowNowAsync(host, place, over, pastNo: missing.Answer == false);
            missing = await MissingAsync();
        }
        return missing is null && Still();
    }

    /// <summary>Done once the question about this folder is answered or put off.</summary>
    private Task ShowNowAsync(IFolderTrustHost host, TrustPlace place, Window over, bool pastNo)
    {
        if (shown.FirstOrDefault(one => !one.Settled && Paths.Same(one.Covers, place.Covers)) is not { } there)
        {
            Shown question = new(host, place, new TaskCompletionSource()) { Over = over, PastNo = pastNo };
            UnawaitedWork.Observe(ShowAsync(question));
            return question.Done.Task;
        }
        if (there.Host == host)
        {
            return there.Done.Task;
        }
        // It moves to the window the person asks from, and whoever waits for it waits on.
        there.Settled = there.Moved = true;
        there.Dialog.Close();
        UnawaitedWork.Observe(ShowAsync(new Shown(host, place, there.Done) { Over = over, PastNo = pastNo }));
        return there.Done.Task;
    }

    /// <summary>Shows what waits in the window in front, where that has no other dialog open. A question already on show
    /// elsewhere is not shown twice.</summary>
    public void Pump()
    {
        IFolderTrustHost? front = windows.Keys.FirstOrDefault(host => host.IsInFront);
        // A question that has just closed has its answer taken in first, which may settle what comes next.
        if (following > 0 || front is null || !front.Owner.IsVisible || shown.Any(one => one.Host == front))
        {
            return;
        }
        if (front.Owner.OwnedWindows is [.., var other])
        {
            // Asked once that one has gone.
            other.Closed -= OtherClosed;
            other.Closed += OtherClosed;
            return;
        }
        wants.RemoveAll(want => want.Host == front && !want.Still());
        if (wants.FirstOrDefault(want => want.Host == front && !shown.Any(one => Paths.Same(one.Covers, want.Place.Covers))) is { } next)
        {
            UnawaitedWork.Observe(ShowAsync(new Shown(front, next.Place, new TaskCompletionSource())));
        }
    }

    /// <summary>Runs after what is under way now: a dialog closing, a window coming forward.</summary>
    public static void Later(Action then) => Dispatcher.UIThread.Post(then);

    private void OtherClosed(object? sender, EventArgs e) => Later(Pump);

    private void Ask(IFolderTrustHost host, TrustPlace place, Func<bool> still)
    {
        bool Same(string covers) => Paths.Same(covers, place.Covers);
        if (putOff.Any(one => one.Host == host && Same(one.Covers)) || wants.Any(want => want.Host == host && Same(want.Place.Covers) && want.Still()))
        {
            return;
        }
        wants.RemoveAll(want => want.Host == host && Same(want.Place.Covers));
        wants.Add(new Want(host, place, still));
        // A notice that a server waits goes, as the question is to come.
        ShowTrustNotices();
        Pump();
    }

    private async Task ShowAsync(Shown question)
    {
        (IFolderTrustHost host, TrustPlace place) = (question.Host, question.Place);
        shown.Add(question);
        ShowTrustNotices();
        TrustAnswer? answer = await Dialogs.ShowAsync<TrustAnswer?>(question.Dialog, question.Over);
        shown.Remove(question);
        // One closed by the controller was answered elsewhere: the others that waited have heard that.
        if (!question.Settled)
        {
            List<IFolderTrustHost> waiting = [.. wants.Where(want => Paths.Same(want.Place.Covers, place.Covers))
                .Select(want => want.Host).Append(host).Distinct()];
            wants.RemoveAll(want => Paths.Same(want.Place.Covers, place.Covers));
            if (answer is not { } given)
            {
                putOff.AddRange(waiting.Where(windows.ContainsKey).Select(one => (place.Covers, one)));
            }
            else if (!trust.Answer(place, given))
            {
                host.ShowNotice(FolderTrustWords.NotKept);
            }
        }
        if (!question.Moved)
        {
            question.Done.TrySetResult();
        }
        // After an answer it is said once what that changes is known, or the notice would flash before the server starts.
        if (answer is null)
        {
            ShowTrustNotices();
        }
        Later(Pump);
    }

    private void ShowTrustNotices()
    {
        foreach (IFolderTrustHost host in windows.Keys.ToList())
        {
            host.ShowTrustNotice();
        }
    }

    /// <summary>Raised on whatever thread made the change, which nothing may be thrown on.</summary>
    private void Heard() => Dispatcher.UIThread.Post(() => UnawaitedWork.Observe(FollowAsync()));

    private async Task FollowAsync()
    {
        following++;
        try
        {
            await SettleAsync();
        }
        finally
        {
            following--;
        }
        ShowTrustNotices();
        Pump();
    }

    private async Task SettleAsync()
    {
        // Known since the start, so nothing is waited for here: a tab whose server has just ended would be asked about before it
        // is marked below as one not to ask about.
        Predicate<string> byItself = await alone;
        TrustAnswers was = answers;
        bool wasOn = on;
        (answers, on) = (trust.Answers, AppFeatures.FolderTrust.IsOn);
        change = new object();
        // Trust taken back, or the switch turned on again: what is open is not asked about over it. An answer that gave way to
        // a yes over it, as a no does to Trust Parent Folder, left its folder trusted: nothing was taken back.
        if ((on && !wasOn) || was.Trusted.Concat(was.Refused).Except(answers.Trusted.Concat(answers.Refused), Paths.Comparer)
            .Any(gone => answers.Nearest(gone, byItself) != true))
        {
            foreach (EditorTab tab in windows.Keys.SelectMany(host => host.Editors))
            {
                quiet.AddOrUpdate(tab, change);
            }
        }
        foreach (IFolderTrustHost host in windows.Keys.ToList())
        {
            host.TrustChanged();
        }
        foreach (IFolderTrustHost host in windows.Keys.ToList())
        {
            if (host.Folder is { } folder)
            {
                bool trusted = await Task.Run(() => trust.Look(folder).Grant is not null);
                host.FolderStands(folder, trusted);
            }
        }
        // What is settled now is dropped, and a question on show is closed.
        List<(TrustPlace Place, bool PastNo)> asked = [.. wants.Select(want => (want.Place, false))
            .Concat(shown.Select(question => (question.Place, question.PastNo)))];
        List<string> settled = await Task.Run(() => asked
            .Where(one => trust.Look(one.Place.Folder) is var look && (look.Grant is not null || (look.Answer is not null && !one.PastNo)))
            .Select(one => one.Place.Covers).ToList());
        bool Settled(string covers) => settled.Contains(covers, Paths.Comparer);
        wants.RemoveAll(want => Settled(want.Place.Covers));
        foreach (Shown question in shown.Where(question => Settled(question.Covers)).ToList())
        {
            question.Settled = true;
            question.Dialog.Close();
        }
    }

    /// <summary>Runs after what the window is looking up already.</summary>
    private void Then(IFolderTrustHost host, Func<Task> work)
    {
        if (!windows.TryGetValue(host, out Task? before))
        {
            return;
        }
        Task after = After(before, work);
        windows[host] = after;
        UnawaitedWork.Observe(after);

        static async Task After(Task before, Func<Task> work)
        {
            // One that failed has been told of, and holds up nothing.
            await before.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
            await work();
        }
    }

    private sealed record Want(IFolderTrustHost Host, TrustPlace Place, Func<bool> Still);

    private sealed class Shown(IFolderTrustHost host, TrustPlace place, TaskCompletionSource done)
    {
        public IFolderTrustHost Host { get; } = host;

        /// <summary>What it stands over: the window, or a dialog of it that needs the answer.</summary>
        public Window Over { get; init; } = host.Owner;

        public TrustPlace Place { get; } = place;

        public string Covers => Place.Covers;

        public TrustDialog Dialog { get; } = new(place);

        /// <summary>Done once it is answered or put off, which one moved to another window is not yet.</summary>
        public TaskCompletionSource Done { get; } = done;

        /// <summary>Set as the controller closes it: an answer came from elsewhere, or it moves.</summary>
        public bool Settled { get; set; }

        public bool Moved { get; set; }

        /// <summary>Asked though the folder has its no, which then does not settle it: only trust does.</summary>
        public bool PastNo { get; init; }
    }
}

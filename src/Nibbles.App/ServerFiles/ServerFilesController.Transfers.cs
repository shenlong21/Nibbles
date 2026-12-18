using System.Diagnostics;
using Avalonia.Threading;
using Nibbles.Core.Remote;
using Nibbles.Core.Transfers;
using Passenger.Core;

namespace Nibbles.App.ServerFiles;

/// <summary>What the status bar says of the transfer that is running.</summary>
/// <param name="Text">The words: files and bytes done, and the server.</param>
/// <param name="Tip">The tip: that a click stops it.</param>
internal sealed record JobStatus(string Text, string Tip);

/// <summary>
/// Upload and download: files and folders dragged from the Explorer or the system's file manager onto a page, or chosen
/// through the system's picker, are copied to the server; rows of a page dragged onto the Explorer, or chosen with Download…,
/// are copied from it. Each is a job on the thread pool (<see cref="Transfer"/>), holding the page's one session of its own
/// (so closing the page does not cut it) and using it a piece at a time, so the window, the page and the files open from it
/// are never held. Jobs on one server run in the order they were asked; a click on the status bar's item stops the one
/// running. A clash asks, in the window, what to do; at the end the status bar says what was copied, skipped and failed, and
/// where any failed the page's banner names the first.
/// </summary>
internal sealed partial class ServerFilesController
{
    private readonly List<Job> jobs = [];
    private readonly Dictionary<Guid, Task> tails = [];
    private readonly List<Activity> activities = [];

    /// <summary>Gives the files chosen where the picker would ask; a test answers here.</summary>
    internal Func<Task<IReadOnlyList<string>>>? FilesPicked { get; set; }

    /// <summary>Gives the folder chosen where the picker would ask (a folder to upload, a folder to download into); null where
    /// the person gave up. A test answers here.</summary>
    internal Func<Task<string?>>? FolderPicked { get; set; }

    /// <summary>Whether a transfer is running or waiting that has not been told to stop: the window asks before it closes.</summary>
    public bool Transferring => jobs.Any(job => !job.Cancel.IsCancellationRequested);

    /// <summary>Whether there is anything the status bar's item would stop: a transfer, or a count or a delete of a folder.</summary>
    public bool CanStop => Transferring || activities.Any(busy => !busy.Cancel.IsCancellationRequested);

    /// <summary>The transfers of the page still running or waiting, which the tests count.</summary>
    internal int Jobs => jobs.Count;

    /// <summary>Whether a drag is rows of a page that is still open: the Explorer takes only such a drag.</summary>
    public bool CanTake(DragItems items) => items.Own is ServerDrag drag && pages.ContainsKey(drag.ConnectionId);

    private void WireTransfers(PageState state)
    {
        ServerPage page = state.Page;
        page.UploadRequested += folder => Observe(ChooseAndUploadAsync(state, folder));
        page.DownloadRequested += rows => Observe(ChooseAndDownloadAsync(state, rows));
        page.DroppedFiles += (paths, row) => Upload(page.Connection, paths, row?.FullPath ?? page.Folder);
    }

    // ---- asking ----

    private async Task ChooseAndUploadAsync(PageState state, bool folder)
    {
        string where = state.Page.Folder;
        IReadOnlyList<string> paths;
        if (folder)
        {
            paths = await PickFolderAsync(ServerFilesWords.UploadFolderTitle) is { } chosen ? [chosen] : [];
        }
        else
        {
            paths = await PickFilesAsync(ServerFilesWords.UploadFilesTitle);
        }
        Upload(state.Page.Connection, paths, where);
    }

    private async Task ChooseAndDownloadAsync(PageState state, IReadOnlyList<RemoteEntry> rows)
    {
        if (rows.Count > 0 && await PickFolderAsync(ServerFilesWords.DownloadTitle) is { } folder)
        {
            Download(new ServerDrag(state.Page.Connection.Id, rows), folder);
        }
    }

    private Task<IReadOnlyList<string>> PickFilesAsync(string title) => FilesPicked?.Invoke() ?? host.PickFilesAsync(title);

    private Task<string?> PickFolderAsync(string title) => FolderPicked?.Invoke() ?? host.PickFolderAsync(title);

    // ---- starting and stopping ----

    /// <summary>Copies files and folders of this computer into a folder of a server whose page is open.</summary>
    public void Upload(Connection connection, IReadOnlyList<string> paths, string folder)
    {
        if (paths.Count > 0 && pages.ContainsKey(connection.Id))
        {
            Enqueue(new Job(upload: true, connection, Acquire(connection), paths, folder));
        }
    }

    /// <summary>Copies the rows of a page, as they were dragged, into a folder of this computer.</summary>
    public void Download(ServerDrag drag, string localFolder)
    {
        if (drag.Entries.Count > 0 && pages.TryGetValue(drag.ConnectionId, out PageState? state))
        {
            Connection connection = state.Page.Connection;
            Enqueue(new Job(upload: false, connection, Acquire(connection), [.. drag.Entries.Select(entry => entry.FullPath)], localFolder));
        }
    }

    /// <summary>Stops the transfer that is running (or, none having begun, the first waiting): what was copied stays, and what
    /// was being written is taken away.</summary>
    public void StopTransfer()
    {
        // A count or a delete is what the person is waiting on, and is shown first: it is stopped before a transfer is.
        if (activities.FirstOrDefault(busy => !busy.Cancel.IsCancellationRequested) is { } waiting)
        {
            waiting.Cancel.Cancel();
            return;
        }
        (jobs.FirstOrDefault(job => job.Started && !job.Cancel.IsCancellationRequested)
            ?? jobs.FirstOrDefault(job => !job.Cancel.IsCancellationRequested))?.Cancel.Cancel();
    }

    /// <summary>Stops every transfer, running or waiting, as the window closes.</summary>
    public void StopAll()
    {
        foreach (Job job in jobs)
        {
            job.Cancel.Cancel();
        }
        foreach (Activity busy in activities)
        {
            busy.Cancel.Cancel();
        }
    }

    /// <summary>Stops everything, then waits (at most <paramref name="limit"/>) for each to end: a stopped transfer takes its
    /// temporary file off the server through the session, which must be done before the window closes the process.</summary>
    public Task StopAllAndWaitAsync(TimeSpan limit)
    {
        StopAll();
        return Task.WhenAll([.. tails.Values, .. activities.Select(busy => busy.Ended)]).EndedWithin(limit);
    }

    /// <summary>Begins a count or a delete that the status bar shows with the ring, and a click on it stops. Dispose it when
    /// the work is over.</summary>
    private Activity Begin(string text)
    {
        Activity busy = new(this, text);
        activities.Add(busy);
        ShowJobs();
        return busy;
    }

    private void Enqueue(Job job)
    {
        jobs.Add(job);
        Task before = tails.GetValueOrDefault(job.Connection.Id) ?? Task.CompletedTask;
        Task mine = RunJobAsync(job, before);
        tails[job.Connection.Id] = mine;
        ShowJobs();
        Observe(mine);
    }

    // ---- running ----

    private async Task RunJobAsync(Job job, Task before)
    {
        TransferReport? report = null;
        try
        {
            // Ends when the job before has, whatever way: its fault is its own (Enqueue observes it) and does not pass here.
            await before.Ended();
            if (!job.Cancel.IsCancellationRequested)
            {
                job.Started = true;
                ShowJobs();
                report = await TransferAsync(job);
            }
        }
        finally
        {
            jobs.Remove(job);
            Release(job.Hold);
            job.Cancel.Dispose();
            ShowJobs();
        }
        if (report is null)
        {
            host.Say(ServerFilesWords.StoppedBeforeItBegan);
            return;
        }
        await EndedAsync(job, report);
    }

    /// <summary>The copy itself, on the thread pool: the window is not held, and each piece is one step on the session.</summary>
    private async Task<TransferReport> TransferAsync(Job job)
    {
        RemoteSide remote = new(job.Hold.Session);
        LocalSide local = new();
        ITransferSide from = job.Upload ? local : remote;
        ITransferSide to = job.Upload ? remote : local;
        ClashPolicy policy = new(clash => AskClashAsync(clash, job.Upload ? ServerFilesWords.UploadClash : ServerFilesWords.DownloadClash));
        Shown shown = new(seen =>
        {
            if (jobs.Contains(job))
            {
                job.Seen = seen;
                ShowJobs();
            }
        });
        CancellationToken stop = job.Cancel.Token;
        TransferReport report = await Task.Run(() => Transfer.RunAsync(from, to, job.Sources, job.Folder, policy, shown, stop), CancellationToken.None);
        job.Seen = shown.Latest ?? job.Seen;
        return report;
    }

    private async Task EndedAsync(Job job, TransferReport report)
    {
        foreach (string temporary in report.Leftovers)
        {
            // A temporary file the drop kept from being removed: named for the next Reconnect to take away.
            leftovers.Add(new Leftover(job.Connection, false, temporary, temporary));
        }
        pages.TryGetValue(job.Connection.Id, out PageState? state);
        if (state is not null && job.Upload)
        {
            await RelistAsync(state, job.Folder, state.Page.ChosenNames);
        }
        host.Say(ServerFilesWords.Done(job.Upload, report, job.Folder, job.Connection.Address, job.Seen?.FilesDone ?? 0, job.Seen?.FilesTotal ?? 0));
        if (state is not null && report.Failed.Count > 0)
        {
            ServerPage page = state.Page;
            page.ShowBanner(ServerFilesWords.NotCopied(report),
                (ServerFilesWords.ShowAll, () => Observe(host.TellAsync(ServerFilesWords.NotCopiedTitle, ServerFilesWords.NotCopiedList(report)))),
                (ServerFilesWords.Dismiss, () => page.ShowBanner(null)));
        }
    }

    /// <summary>The status bar's item: the transfer running, with how many wait behind it; nothing where there is none.</summary>
    private void ShowJobs()
    {
        if (activities.Count > 0)
        {
            host.ShowJob(new JobStatus(activities[0].Text, ServerFilesWords.StopWorkTip));
            return;
        }
        Job? running = jobs.FirstOrDefault(job => job.Started) ?? jobs.FirstOrDefault();
        host.ShowJob(running is null ? null
            : new JobStatus(ServerFilesWords.Progress(running.Upload, running.Seen, running.Connection.Address, jobs.Count - 1), ServerFilesWords.StopTransferTip));
    }

    /// <summary>A count or a delete of a folder on a server, which the person waits on and can stop.</summary>
    private sealed class Activity : IDisposable
    {
        private readonly ServerFilesController owner;
        private readonly TaskCompletionSource ended = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool disposed;

        public Activity(ServerFilesController owner, string text)
        {
            this.owner = owner;
            Text = text;
        }

        /// <summary>What the status bar says.</summary>
        public string Text { get; private set; }

        public CancellationTokenSource Cancel { get; } = new();

        /// <summary>Ends once the work has, however it ended.</summary>
        public Task Ended => ended.Task;

        /// <summary>Changes what the status bar says, on the window's thread.</summary>
        public void Say(string text)
        {
            if (disposed)
            {
                return;
            }
            Text = text;
            owner.ShowJobs();
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            disposed = true;
            owner.activities.Remove(this);
            Cancel.Dispose();
            owner.ShowJobs();
            ended.TrySetResult();
        }
    }

    /// <summary>One upload or download: what is copied, where to, on which server, and how far it has come.</summary>
    private sealed class Job(bool upload, Connection connection, Hold hold, IReadOnlyList<string> sources, string folder)
    {
        public bool Upload { get; } = upload;

        public Connection Connection { get; } = connection;

        /// <summary>The job's own hold of the session, so that closing the page does not cut it.</summary>
        public Hold Hold { get; } = hold;

        public IReadOnlyList<string> Sources { get; } = sources;

        /// <summary>The folder copied into: on the server for an upload, on this computer for a download.</summary>
        public string Folder { get; } = folder;

        public CancellationTokenSource Cancel { get; } = new();

        public bool Started { get; set; }

        public TransferProgress? Seen { get; set; }
    }

    /// <summary>Takes a transfer's progress from the pool thread to the window's, at most once every
    /// <see cref="Timing.ProgressShown"/>; what a pause kept back is shown when it is over, so a transfer held at a piece still
    /// says how far it has come.</summary>
    private sealed class Shown(Action<TransferProgress> show) : IProgress<TransferProgress>
    {
        private readonly object gate = new();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private TransferProgress? latest;
        private TimeSpan? last;
        private bool waiting;

        /// <summary>The last progress told, shown or not.</summary>
        public TransferProgress? Latest
        {
            get
            {
                lock (gate)
                {
                    return latest;
                }
            }
        }

        public void Report(TransferProgress value)
        {
            TimeSpan wait;
            lock (gate)
            {
                latest = value;
                if (waiting)
                {
                    return;
                }
                wait = last is { } before ? Timing.ProgressShown - (clock.Elapsed - before) : TimeSpan.Zero;
                waiting = true;
            }
            if (wait <= TimeSpan.Zero)
            {
                Flush();
            }
            else
            {
                UnawaitedWork.Observe(FlushLaterAsync(wait));
            }
        }

        private async Task FlushLaterAsync(TimeSpan wait)
        {
            await Task.Delay(wait);
            Flush();
        }

        private void Flush()
        {
            TransferProgress? value;
            lock (gate)
            {
                value = latest;
                waiting = false;
                last = clock.Elapsed;
            }
            if (value is not null)
            {
                Dispatcher.UIThread.Post(() => show(value));
            }
        }
    }
}

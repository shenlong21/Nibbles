using Avalonia.Controls;
using Nibbles.App.SourceControl;
using Nibbles.Core.Preferences;
using Nibbles.Core.Trust;

namespace Nibbles.App.FolderTrust;

/// <summary>The answered folders as Settings lists them, and the taking back of trust: where Git is at work under it, the
/// person is asked first. One a process, used on the UI thread only; <see cref="Listen"/>'s calls come from any.</summary>
internal sealed class TrustedList
{
    private readonly TrustedFolders trust;
    private readonly Func<IEnumerable<IFolderTrustHost>> windows;

    /// <summary>Which answers cover their folder alone; found off the window's thread, as it reads the disk.</summary>
    private readonly Task<Predicate<string>> alone;

    public TrustedList(TrustedFolders trust, Func<IEnumerable<IFolderTrustHost>> windows)
    {
        this.trust = trust;
        this.windows = windows;
        alone = Task.Run(trust.Alone);
    }

    /// <summary>The one the Settings row reads; a setting is declared once, ahead of any window.</summary>
    public static TrustedList? Current { get; set; }

    /// <summary>What a row with no list to listen to holds.</summary>
    public static IDisposable Nothing { get; } = new Listening(() => { });

    /// <summary>Whether turning the switch on now would stop Git's work.</summary>
    public bool TurningOnCutsWork => Cut(repository => !repository.KeepsTrust(trust)).Count > 0;

    public IReadOnlyList<ListedEntry> Entries()
    {
        TrustAnswers answers = trust.Answers;
        return [.. answers.Trusted.Select(folder => (Folder: folder, Yes: true))
            .Concat(answers.Refused.Select(folder => (Folder: folder, Yes: false)))
            .OrderBy(entry => entry.Folder, StringComparer.CurrentCultureIgnoreCase)
            .Select(entry => new ListedEntry(entry.Folder, Detail(answers, entry.Folder, entry.Yes), FolderTrustWords.Forget,
                button => ForgetAsync(entry.Folder, entry.Yes, button)))];
    }

    public IDisposable Listen(Action changed)
    {
        trust.Changed += changed;
        if (!alone.IsCompleted)
        {
            // What the entries say of a folder waits for this.
            alone.ContinueWith(_ => changed(), TaskScheduler.Default);
        }
        return new Listening(() => trust.Changed -= changed);
    }

    /// <summary>False where the person would not have Git stopped to turn the switch on.</summary>
    public Task<bool> AgreesToTurnOnAsync(Window owner) =>
        AgreesAsync(owner, repository => !repository.KeepsTrust(trust), FolderTrustWords.TurnOnTitle, FolderTrustWords.WorkingUnanswered,
            FolderTrustWords.TurnOnAndStop);

    private string Detail(TrustAnswers answers, string folder, bool yes)
    {
        List<string> said = [yes ? FolderTrustWords.Trusted : FolderTrustWords.NotTrusted];
        if (alone.IsCompletedSuccessfully)
        {
            if (alone.Result(folder))
            {
                said.Add(FolderTrustWords.ForItselfAlone);
            }
            if (answers.Without(folder).Nearest(folder, alone.Result) == true)
            {
                said.Add(yes ? FolderTrustWords.StaysTrusted : FolderTrustWords.WouldBeTrusted);
            }
        }
        return string.Join(' ', said);
    }

    private async Task ForgetAsync(string folder, bool yes, object button)
    {
        if (TopLevel.GetTopLevel((Control)button) is not Window owner
            || !await AgreesAsync(owner, repository => !repository.KeepsTrust(trust, folder), FolderTrustWords.ForgetTitle,
                FolderTrustWords.WorkingUnderForgotten, FolderTrustWords.ForgetAndStop))
        {
            return;
        }
        if (!trust.TakeBack(folder) && yes)
        {
            await Dialogs.TellAsync(owner, FolderTrustWords.ForgetTitle, FolderTrustWords.StillKept);
        }
    }

    /// <summary>Asks about the work that would be cut, and again about what began while a question was up; what ended
    /// meanwhile is not waited for.</summary>
    private async Task<bool> AgreesAsync(Window owner, Predicate<Nibbles.Core.SourceControl.Git> cut, string title, string first, string action)
    {
        HashSet<GitJob> agreed = new(ReferenceEqualityComparer.Instance);
        while (true)
        {
            List<(GitJob Job, string Folder)> now = Cut(cut);
            if (now.All(work => agreed.Contains(work.Job)))
            {
                return true;
            }
            agreed.UnionWith(now.Select(work => work.Job));
            if (!await Dialogs.ConfirmAsync(owner, title, FolderTrustWords.Stops(first, now.Select(work => (work.Job.Words, work.Folder))), action))
            {
                return false;
            }
        }
    }

    /// <summary>The jobs under way in any window whose repository <paramref name="cut"/> names.</summary>
    private List<(GitJob Job, string Folder)> Cut(Predicate<Nibbles.Core.SourceControl.Git> cut) => [.. windows()
        .Select(window => (Job: window.GitAtWork, window.Folder))
        .Where(work => work.Job is { For: { TrustEnded: false } repository } && cut(repository))
        .Select(work => (work.Job!, work.Folder ?? work.Job!.For!.Root))];

    private sealed class Listening(Action stop) : IDisposable
    {
        public void Dispose() => stop();
    }
}

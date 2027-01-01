using Nibbles.Core.Features;
using Nibbles.Core.Files;
using Nibbles.Core.State;

namespace Nibbles.Core.Trust;

/// <summary>What is answered to the question of trust.</summary>
public enum TrustAnswer
{
    /// <summary>Trust the folder asked about (<see cref="TrustPlace.Covers"/>).</summary>
    Trust,

    /// <summary>Trust the folder above it (<see cref="TrustPlace.Parent"/>).</summary>
    TrustParent,

    /// <summary>Open without trusting.</summary>
    Refuse,
}

/// <summary>What was found for a folder.</summary>
/// <param name="Place">What is asked about; null where the disk left a doubt (only with the feature off is there then a
/// grant).</param>
/// <param name="Grant">Leave to start programs for it; null where it is not trusted.</param>
/// <param name="Answer">What the person has said: true trusted, false not, null not yet asked.</param>
public sealed record TrustLook(TrustPlace? Place, TrustGrant? Grant, bool? Answer);

/// <summary>The one keeper of which folders are trusted: the answers in force and on disk, and the grants given. Any
/// thread. With <see cref="AppFeatures.FolderTrust"/> off, every folder is granted.</summary>
public sealed class TrustedFolders
{
    private static readonly object Seal = new();

    private readonly Lock gate = new();
    private readonly Func<string> home;
    private readonly List<Given> given = [];
    private TrustAnswers answers;

    /// <param name="file">Where the answers are kept. One that cannot be read trusts nothing.</param>
    /// <param name="home">The home folder, which is never trusted with what is below it.</param>
    public TrustedFolders(KeptFile file, Func<string> home)
    {
        Kept = file;
        this.home = home;
        OnDisk read = file.Read<OnDisk>() ?? new(null, null);
        answers = new TrustAnswers(read.Trusted, read.Refused);
        AppFeatures.FolderTrust.Changed += Review;
    }

    /// <summary>No longer hears the switch, which lives as long as the app and would keep this, and all that listens to it,
    /// with it. The app's one keeper stays to the end; one made for less than that is let go of.</summary>
    public void LetGo() => AppFeatures.FolderTrust.Changed -= Review;

    /// <summary>An answer was given or taken back, or the switch was turned. Raised on the thread that did it.</summary>
    public event Action? Changed;

    /// <summary>The file, which says what was found in it.</summary>
    public KeptFile Kept { get; }

    /// <summary>The answers in force.</summary>
    public TrustAnswers Answers
    {
        get
        {
            lock (gate)
            {
                return answers;
            }
        }
    }

    /// <summary>What a folder is: what would be asked, what was said, and the grant where it is trusted. Reads the disk, so
    /// it is not for the window's thread.</summary>
    public TrustLook Look(string folder)
    {
        TrustPlace? place = TrustPlace.Of(folder, home());
        lock (gate)
        {
            bool off = !AppFeatures.FolderTrust.IsOn;
            if (place is null)
            {
                return new TrustLook(null, off && Path.IsPathFullyQualified(folder) ? Grant(Path.GetFullPath(folder), null, null, read: false) : null, null);
            }
            bool? answer = AnswerFor(answers, place.Folder, place.Top, place.History, TrustPlace.Alone(home()));
            return new TrustLook(place, off || answer == true ? Grant(place.Folder, place.Top, place.History, read: true) : null, answer);
        }
    }

    /// <summary>Takes an answer to what was asked about, keeps it, then puts it in force.</summary>
    /// <returns>False where the disk did not take it: it holds for this run only.</returns>
    public bool Answer(TrustPlace place, TrustAnswer answer)
    {
        if (answer == TrustAnswer.TrustParent && place.Parent is null)
        {
            throw new ArgumentException("The parent of this folder is not offered.", nameof(answer));
        }
        return Change(now =>
        {
            if (answer == TrustAnswer.Refuse)
            {
                return now.With(place.Covers, yes: false);
            }
            // A nearer no, on the folder or between it and what is answered for, would leave it untrusted.
            foreach (string refused in now.Refused.Where(entry => Paths.Within(place.Folder, entry) && Paths.Within(entry, place.Covers)))
            {
                now = now.Without(refused);
            }
            // The question named where the history is kept: a yes to it is one to that as well, though a no stands there.
            if (place.History is { } history && now.Nearest(history, TrustPlace.Alone(home())) == false)
            {
                now = now.With(place.Covers, yes: true);
            }
            return now.With(answer == TrustAnswer.TrustParent ? place.Parent! : place.Covers, yes: true);
        });
    }

    /// <summary>Forgets what was said of a folder, yes or no, and ends the grants that stood on it.</summary>
    /// <returns>False where the disk did not take it: a yes taken back is in force again at the next start.</returns>
    public bool TakeBack(string folder) => Change(now => now.Without(folder));

    /// <summary>Which folders are covered only by an answer for themselves: a disk, the home folder and a folder that holds
    /// it. Follows the home folder's links on the disk, so it is not for the window's thread; what it gives back reads no
    /// more.</summary>
    public Predicate<string> Alone() => TrustPlace.Alone(home());

    /// <summary>Whether the answers in force, less what was said of <paramref name="forgotten"/>, have a yes behind a grant,
    /// whatever the switch says. False for a grant that has ended.</summary>
    internal bool Holds(TrustGrant grant, string? forgotten = null)
    {
        lock (gate)
        {
            TrustAnswers next = forgotten is null ? answers : answers.Without(forgotten);
            return given.Find(one => ReferenceEquals(one.Grant, grant)) is { } one && Behind(one, next, TrustPlace.Alone(home()));
        }
    }

    internal static void MustBeSeal(object seal)
    {
        if (!ReferenceEquals(seal, Seal))
        {
            throw new InvalidOperationException("Only TrustedFolders makes a TrustGrant.");
        }
    }

    /// <summary>Written before it is in force, so that a crash between the two asks again.</summary>
    private bool Change(Func<TrustAnswers, TrustAnswers> change)
    {
        bool kept;
        List<TrustGrant> ended;
        lock (gate)
        {
            TrustAnswers next = change(answers);
            try
            {
                kept = Kept.Write(new OnDisk([.. next.Trusted], [.. next.Refused]));
            }
            catch (Exception refused) when (refused is IOException or UnauthorizedAccessException)
            {
                kept = false;
            }
            answers = next;
            ended = Unheld();
        }
        Tell(ended);
        return kept;
    }

    private void Review()
    {
        List<TrustGrant> ended;
        lock (gate)
        {
            ended = Unheld();
        }
        Tell(ended);
    }

    /// <summary>Takes out the grants that no longer have a yes behind them; with the feature off none is taken.</summary>
    private List<TrustGrant> Unheld()
    {
        if (!AppFeatures.FolderTrust.IsOn)
        {
            return [];
        }
        Predicate<string> alone = TrustPlace.Alone(home());
        List<Given> gone = [.. given.Where(one => !Behind(one, answers, alone))];
        given.RemoveAll(gone.Contains);
        return [.. gone.Select(one => one.Grant)];
    }

    /// <summary>Ends the grants and says so, outside the lock: both run other people's code. What fails as one grant ends is
    /// thrown only once every other has ended and the change is told: none may live on because of it.</summary>
    private void Tell(List<TrustGrant> ended)
    {
        List<Exception> failures = [];
        foreach (TrustGrant grant in ended)
        {
            try
            {
                grant.End();
            }
            catch (AggregateException failed)
            {
                failures.AddRange(failed.InnerExceptions);
            }
        }
        Changed?.Invoke();
        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }

    /// <summary>Whether these answers have a yes behind a grant; one given with no place read has none.</summary>
    private static bool Behind(Given one, TrustAnswers answers, Predicate<string> alone) =>
        one.Read && AnswerFor(answers, one.Grant.Folder, one.Grant.Top, one.History, alone) == true;

    /// <summary>Trusted where the nearest answer over the folder and the nearest over its repository's top are both yes; a
    /// wide top has no say. A no over the place where the repository's history is kept is a no here too, unless this very
    /// folder was given its yes: that question named the place.</summary>
    private static bool? AnswerFor(TrustAnswers answers, string folder, string? top, string? history, Predicate<string> alone)
    {
        string covers = top is null || alone(top) ? folder : top;
        if (history is not null && answers.Nearest(history, alone) == false && !answers.Trusted.Contains(covers, Paths.Comparer))
        {
            return false;
        }
        bool? own = answers.Nearest(folder, alone);
        bool? above = top is null || alone(top) ? true : answers.Nearest(top, alone);
        return own == false || above == false ? false : own == true && above == true ? true : null;
    }

    /// <summary>The grant that stands for a folder, or a new one, so that all who hold it hear its end.</summary>
    private TrustGrant Grant(string folder, string? top, string? history, bool read)
    {
        if (given.Find(one => one.Read == read && Paths.Same(one.Grant.Folder, folder) && Paths.Same(one.Grant.Top, top)
            && Paths.Same(one.History, history)) is { } has)
        {
            return has.Grant;
        }
        TrustGrant grant = new(Seal, folder, top);
        given.Add(new Given(grant, history, read));
        return grant;
    }

    /// <param name="Grant">The grant.</param>
    /// <param name="History">Where its repository keeps its history, when that is elsewhere.</param>
    /// <param name="Read">Whether the disk said what the folder is; one given without (the feature off) ends as the feature
    /// comes on.</param>
    private sealed record Given(TrustGrant Grant, string? History, bool Read);

    private sealed record OnDisk(List<string?>? Trusted, List<string?>? Refused);
}

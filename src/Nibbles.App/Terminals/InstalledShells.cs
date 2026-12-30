using Avalonia.Threading;
using Nibbles.Core.Scripts;

namespace Nibbles.App.Terminals;

/// <summary>What one search found: the shells on this computer, and the name of the system's own.</summary>
internal sealed record ShellsFound(IReadOnlyList<TerminalShell> Shells, string SystemName)
{
    /// <summary>Whether another answer offers the same, under the same names, and starts the same programs.</summary>
    public bool SameAs(ShellsFound? other) => other is not null && SystemName == other.SystemName
        && Shells.Select(shell => (shell.Id, shell.Program)).SequenceEqual(other.Shells.Select(shell => (shell.Id, shell.Program)));
}

/// <summary>The shells on this computer, as the last search found them: what the menu, the palette, the terminal's list and
/// Settings offer. It only offers: a terminal looks for its own shell again as it opens. One for the process, and it holds
/// nothing of a window. Read and written on the window's thread.</summary>
internal static class InstalledShells
{
    private static ShellsFound? answer;
    private static Func<string?, ShellsFound> search = Search;
    private static Task? searching;

    /// <summary>Which hook is in place, so a search begun before it changed is dropped.</summary>
    private static int generation;

    /// <summary>Raised on the window's thread where a search's answer differs from the one held. Let go of it when done: it
    /// outlives every window.</summary>
    public static event Action? Changed;

    /// <summary>The shells found, in the order they are offered; none until <see cref="Searched"/>.</summary>
    public static IReadOnlyList<TerminalShell> Shells => answer?.Shells ?? [];

    /// <summary>The name of the system's own shell; null until <see cref="Searched"/>.</summary>
    public static string? SystemName => answer?.SystemName;

    /// <summary>Whether a search has ended yet.</summary>
    public static bool Searched => answer is not null;

    /// <summary>One of the shells found, by its id; null where it was not.</summary>
    public static TerminalShell? Of(string id) => Shells.FirstOrDefault(shell => shell.Id == id);

    /// <summary>Searches again, off the window's thread, unless a search is running already. <paramref name="folder"/> is the
    /// asking window's open one, which is never looked in.</summary>
    public static void Look(string? folder)
    {
        if (searching is { IsCompleted: false })
        {
            return;
        }
        Func<string?, ShellsFound> find = search;
        int of = generation;
        // Taken here, on the window's thread: asked for on the pool's, after that thread's dispatcher has gone, one would be
        // made there and be everyone's. An answer for a dispatcher that is gone is never run.
        Dispatcher window = Dispatcher.UIThread;
        searching = Task.Run(() =>
        {
            ShellsFound found = find(folder);
            window.Post(() => Take(found, of));
        });
        Passenger.Core.UnawaitedWork.Observe(searching);
    }

    /// <summary>The search begun last, for the tests.</summary>
    internal static Task? Looking => searching;

    /// <summary>How many listen to <see cref="Changed"/>, for the tests: a list that closed, or a window, must not.</summary>
    internal static int Listeners => Changed?.GetInvocationList().Length ?? 0;

    /// <summary>A test's hook: nothing is held, and <paramref name="finds"/> is every search, until what is returned is
    /// disposed.</summary>
    internal static IDisposable Searching(Func<string?, ShellsFound> finds)
    {
        Held before = new(answer, search);
        Set(null, finds);
        return before;
    }

    /// <summary>A test's hook: <paramref name="given"/> is held, and is what every search finds, until what is returned is
    /// disposed; null is a computer not yet searched, whose searches never answer.</summary>
    internal static IDisposable Holding(ShellsFound? given)
    {
        Held before = new(answer, search);
        Set(given, _ => given!);
        return before;
    }

    private static ShellsFound Search(string? folder) => new(TerminalShells.Found(folder), TerminalShells.System(folder).Name);

    private static void Take(ShellsFound? found, int of)
    {
        if (of == generation && found is not null && !found.SameAs(answer))
        {
            answer = found;
            Changed?.Invoke();
        }
    }

    private static void Set(ShellsFound? held, Func<string?, ShellsFound> finds)
    {
        generation++;
        searching = null;
        search = finds;
        answer = held;
        Changed?.Invoke();
    }

    private sealed class Held(ShellsFound? answer, Func<string?, ShellsFound> search) : IDisposable
    {
        public void Dispose() => Set(answer, search);
    }
}

using Nibbles.Core.Files;

namespace Nibbles.Core.Trust;

/// <summary>The yeses and noes given for folders, as a value: no disk is touched. A folder is never in both.</summary>
public sealed class TrustAnswers
{
    /// <param name="trusted">The folders answered with a yes. An entry that is empty or no full path is dropped.</param>
    /// <param name="refused">Those answered with a no, which holds for a folder that is in both.</param>
    public TrustAnswers(IEnumerable<string?>? trusted = null, IEnumerable<string?>? refused = null)
    {
        Refused = Kept(refused);
        Trusted = [.. Kept(trusted).Where(folder => !Refused.Contains(folder, Paths.Comparer))];
    }

    public IReadOnlyList<string> Trusted { get; }

    public IReadOnlyList<string> Refused { get; }

    /// <summary>The answer that holds for a folder: that of the nearest folder which is it or holds it. Null where none was
    /// given.</summary>
    /// <param name="folder">A real path.</param>
    /// <param name="alone">Whether an answer for a folder covers that folder only, and nothing below it.</param>
    public bool? Nearest(string folder, Predicate<string> alone)
    {
        string? nearest = Paths.Innermost(folder, Trusted.Concat(Refused).Where(entry => Paths.Same(entry, folder) || !alone(entry)));
        return nearest is null ? null : !Refused.Contains(nearest, Paths.Comparer);
    }

    /// <summary>These answers with a folder answered for, in place of what was said of it before.</summary>
    public TrustAnswers With(string folder, bool yes)
    {
        TrustAnswers without = Without(folder);
        return yes
            ? new TrustAnswers(without.Trusted.Append(folder), without.Refused)
            : new TrustAnswers(without.Trusted, without.Refused.Append(folder));
    }

    /// <summary>These answers with nothing said of a folder itself.</summary>
    public TrustAnswers Without(string folder)
    {
        string plain = Path.TrimEndingDirectorySeparator(folder);
        return new TrustAnswers(Trusted.Where(entry => !Paths.Same(entry, plain)), Refused.Where(entry => !Paths.Same(entry, plain)));
    }

    private static IReadOnlyList<string> Kept(IEnumerable<string?>? entries) => [.. (entries ?? [])
        .OfType<string>()
        .Where(Path.IsPathFullyQualified)
        .Select(Path.TrimEndingDirectorySeparator)
        .Distinct(Paths.Comparer)];
}

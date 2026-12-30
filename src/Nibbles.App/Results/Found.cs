using Nibbles.Core.Files;

namespace Nibbles.App.Results;

/// <summary>What a search or Find Usages found, kept in the Find window: its tab's name, its lines, and how to look again
/// where that can be done. <paramref name="Folder"/> is the one the files are told from, null where none was open.</summary>
internal sealed record Found(string Title, string? Folder, IReadOnlyList<SearchLine> Lines, Func<Task<IReadOnlyList<SearchLine>>>? Again = null);

/// <summary>A row of the Find window's list: a file with how many of its lines were found, or one of those lines.</summary>
internal sealed record FoundRow(string File, SearchLine? Line, int Count = 0)
{
    public bool IsFile => Line is null;
}

namespace Nibbles.Core.Files;

/// <summary>One file or folder a typed path could go on with.</summary>
public sealed record PathChoice(string Name, bool IsFolder);

/// <summary>What a path being typed can be completed with: the files and folders of the folder before its last separator,
/// those that begin with what follows it.</summary>
public sealed class PathChoices
{
    private const int Most = 200;

    private PathChoices(string head, string partial, IReadOnlyList<PathChoice> choices)
    {
        Head = head;
        Partial = partial;
        Choices = choices;
    }

    /// <summary>The typed text up to and with its last separator.</summary>
    public string Head { get; }

    /// <summary>The typed text after it.</summary>
    public string Partial { get; }

    /// <summary>Folders first, then files, each by name.</summary>
    public IReadOnlyList<PathChoice> Choices { get; }

    /// <summary>What the text becomes with this choice: a folder gets a separator after it, to go on in.</summary>
    public string With(PathChoice choice) => $"{Head}{choice.Name}{(choice.IsFolder ? Path.DirectorySeparatorChar : string.Empty)}";

    /// <summary>The text as far as every choice agrees (the longest name they all begin with), or the one choice whole; the
    /// text as it is where nothing is gained.</summary>
    public string Completed()
    {
        if (Choices.Count == 0)
        {
            return Head + Partial;
        }
        if (Choices.Count == 1)
        {
            return With(Choices[0]);
        }
        string common = Choices[0].Name;
        foreach (PathChoice choice in Choices)
        {
            int same = 0;
            while (same < common.Length && same < choice.Name.Length && string.Equals(common[same].ToString(), choice.Name[same].ToString(), Paths.Comparison))
            {
                same++;
            }
            common = common[..same];
        }
        return common.Length > Partial.Length ? Head + common : Head + Partial;
    }

    public static PathChoices Of(string folder, string typed)
    {
        int cut = typed.LastIndexOfAny(['/', '\\']) + 1;
        string head = typed[..cut];
        string partial = typed[cut..];
        List<PathChoice> found = [];
        try
        {
            string where = head.Length == 0 ? folder : Path.GetFullPath(Path.IsPathRooted(head) ? head : Path.Combine(folder, head));
            if (Directory.Exists(where))
            {
                foreach (string entry in Directory.EnumerateFileSystemEntries(where))
                {
                    string name = Path.GetFileName(entry);
                    if (name.StartsWith(partial, Paths.Comparison))
                    {
                        found.Add(new(name, Directory.Exists(entry)));
                    }
                }
            }
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // A folder that cannot be read has nothing to offer.
        }
        found.Sort((a, b) => a.IsFolder != b.IsFolder ? (a.IsFolder ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return new(head, partial, found.Count > Most ? found[..Most] : found);
    }
}

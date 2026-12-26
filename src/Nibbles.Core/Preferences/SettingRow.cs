namespace Nibbles.Core.Preferences;

/// <summary>Where a setting's row stands in Settings and what finds it: its page, its label, the words a search matches
/// beside those, and a note under its editor where what it does needs saying.</summary>
public sealed record SettingRow(string Page, string Label, string? Note, string SearchWords)
{
    /// <summary>The .editorconfig keys that say over it, which its note names and under which Settings says what the open
    /// folder's .editorconfig files set.</summary>
    public EditorConfigOver? Over { get; init; }

    /// <summary>The note as Settings shows it: its own words, then the keys that say over it.</summary>
    public string? NoteShown => Over is null ? Note : Note is null ? Over.Words : $"{Note} {Over.Words}";
}

/// <summary>What a row takes effect under, and the words said on it while it does not ("while wrapping is off").</summary>
public sealed record SettingWhen<T>(Func<T, bool> Holds, string Why)
{
    /// <summary>Another condition the row needs as well, with its own reason.</summary>
    public SettingWhen<T>? And { get; init; }

    /// <summary>Why the row is off in <paramref name="settings"/>; null while it is on.</summary>
    public string? Off(T settings) => Holds(settings) ? And?.Off(settings) : Why;
}

/// <summary>The .editorconfig keys a folder's .editorconfig says over a row's setting by.</summary>
public sealed record EditorConfigOver(IReadOnlyList<string> Keys)
{
    /// <summary>What the row's note says of them.</summary>
    public string Words => $"An .editorconfig's {string.Join(" or ", Keys)} says over this.";
}

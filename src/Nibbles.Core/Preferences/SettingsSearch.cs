namespace Nibbles.Core.Preferences;

/// <summary>What a search of Settings keeps: the pages (with those above them), the settings shown, and whether nothing
/// matched.</summary>
public sealed record SettingsKept<T>(IReadOnlySet<string> Pages, IReadOnlyList<Setting<T>> Settings, bool Nothing) where T : class, new()
{
    /// <summary>The first kept page, in the tree's order, that has a setting kept; else the first kept page.</summary>
    public string? First(SettingsPages pages) =>
        pages.Tree().Select(p => p.Page.Id).FirstOrDefault(id => Settings.Any(s => s.Row!.Page == id))
        ?? pages.Tree().Select(p => p.Page.Id).FirstOrDefault(Pages.Contains);
}

/// <summary>Which pages and settings of Settings a typed search keeps.</summary>
public static class SettingsSearch
{
    /// <summary>Keeps the settings whose row's text (its page's path, label, note and search words) holds every word typed,
    /// ordinal and ignoring case, and the pages they stand on with those above them. A page's name matching keeps all its
    /// rows, since its path is in each row's text. A page with no row of its own is kept where its path matches. Nothing
    /// typed keeps everything.</summary>
    public static SettingsKept<T> Keep<T>(SettingsPages pages, IReadOnlyList<Setting<T>> settings, string? query) where T : class, new()
    {
        string[] words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        List<Setting<T>> rows = [.. settings.Where(s => s.Row is not null)];
        List<Setting<T>> kept = [.. rows.Where(s => Matches(Text(pages, s.Row!), words))];
        HashSet<string> keptPages = new(StringComparer.Ordinal);
        foreach (Setting<T> setting in kept)
        {
            AddWithAbove(pages, keptPages, setting.Row!.Page);
        }
        foreach (SettingsPage page in pages.All.Where(p => !rows.Any(s => s.Row!.Page == p.Id) && Matches(pages.PathOf(p.Id), words)))
        {
            AddWithAbove(pages, keptPages, page.Id);
        }
        return new SettingsKept<T>(keptPages, kept, keptPages.Count == 0);
    }

    private static void AddWithAbove(SettingsPages pages, HashSet<string> into, string id)
    {
        into.Add(id);
        foreach (SettingsPage above in pages.Above(id))
        {
            into.Add(above.Id);
        }
    }

    private static string Text(SettingsPages pages, SettingRow row) =>
        $"{pages.PathOf(row.Page)} {row.Label} {row.NoteShown} {row.SearchWords}";

    private static bool Matches(string text, string[] words) =>
        words.All(word => text.Contains(word, StringComparison.OrdinalIgnoreCase));
}

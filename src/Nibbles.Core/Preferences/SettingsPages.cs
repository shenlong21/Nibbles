namespace Nibbles.Core.Preferences;

/// <summary>A page of Settings: its id (what a link names), its name, and the page it stands under, if any.</summary>
public sealed record SettingsPage(string Id, string Name, string? Parent = null);

/// <summary>The pages of Settings as a tree, in the order they are declared.</summary>
public sealed class SettingsPages
{
    /// <summary>What stands between a page's name and its parent's in a path.</summary>
    public const string PathSeparator = " › ";

    private readonly Dictionary<string, SettingsPage> byId;

    public SettingsPages(IReadOnlyList<SettingsPage> pages)
    {
        All = pages;
        byId = [];
        foreach (SettingsPage page in pages)
        {
            if (!byId.TryAdd(page.Id, page))
            {
                throw new ArgumentException($"Page {page.Id} is declared twice", nameof(pages));
            }
        }
        foreach (SettingsPage page in pages.Where(p => p.Parent is not null && !byId.ContainsKey(p.Parent)))
        {
            throw new ArgumentException($"Page {page.Id} stands under {page.Parent}, which is not a page", nameof(pages));
        }
    }

    /// <summary>Every page, a parent before the pages under it as declared.</summary>
    public IReadOnlyList<SettingsPage> All { get; }

    public SettingsPage? Find(string id) => byId.GetValueOrDefault(id);

    public bool Has(string id) => byId.ContainsKey(id);

    /// <summary>The pages with no parent.</summary>
    public IEnumerable<SettingsPage> Roots => All.Where(p => p.Parent is null);

    /// <summary>The pages directly under a page.</summary>
    public IEnumerable<SettingsPage> Under(string id) => All.Where(p => string.Equals(p.Parent, id, StringComparison.Ordinal));

    /// <summary>The pages above a page, the nearest first.</summary>
    public IEnumerable<SettingsPage> Above(string id)
    {
        for (string? up = byId[id].Parent; up is not null; up = byId[up].Parent)
        {
            yield return byId[up];
        }
    }

    /// <summary>How deep a page stands: 0 for a root.</summary>
    public int Depth(string id) => Above(id).Count();

    /// <summary>A page's names from the root: "Appearance › Layout".</summary>
    public string PathOf(string id) => string.Join(PathSeparator, Above(id).Reverse().Select(p => p.Name).Append(byId[id].Name));

    /// <summary>The pages in tree order, each with its depth (a page before those under it).</summary>
    public IEnumerable<(SettingsPage Page, int Depth)> Tree()
    {
        foreach ((SettingsPage page, int depth) in Walk(null, 0))
        {
            yield return (page, depth);
        }
    }

    private IEnumerable<(SettingsPage, int)> Walk(string? parent, int depth)
    {
        foreach (SettingsPage page in All.Where(p => string.Equals(p.Parent, parent, StringComparison.Ordinal)))
        {
            yield return (page, depth);
            foreach ((SettingsPage, int) below in Walk(page.Id, depth + 1))
            {
                yield return below;
            }
        }
    }
}

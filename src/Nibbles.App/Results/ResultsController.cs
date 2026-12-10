using Avalonia.Controls.Primitives;

namespace Nibbles.App.Results;

/// <summary>The Find window's work: what each search and Find Usages found is kept under a tab of its own until closed, the
/// oldest going first once there are many, and a search can be run again.</summary>
internal sealed class ResultsController
{
    /// <summary>The words of the link that keeps what a popup found in this window (Find in Files, Usages).</summary>
    public const string OpenInFindWindow = "Open in Find Window";

    private const int MostKept = 8;

    private readonly IResultsHost host;
    private readonly ResultsView view;
    private readonly List<(ToggleButton Tab, Found Found)> kept = [];
    private ToggleButton? open;

    public ResultsController(IResultsHost host, ResultsView view)
    {
        this.host = host;
        this.view = view;
        view.HideRequested += () => host.ShowPanel(false);
        view.TabChosen += Show;
        view.LineChosen += line => host.OpenAt(line.File, line.Line, line.Column, line.Length);
        view.AgainRequested += Again;
        Show(null);
    }

    /// <summary>Keeps what was found, in place of what the same words found before, and brings the window into view.</summary>
    public void Add(Found found)
    {
        int at = kept.FindIndex(each => each.Found.Title == found.Title);
        ToggleButton tab;
        if (at >= 0)
        {
            tab = kept[at].Tab;
            kept[at] = (tab, found);
        }
        else
        {
            if (kept.Count >= MostKept)
            {
                Close(kept[0].Tab);
            }
            ToggleButton? added = null;
            added = tab = view.Tabs.Add(found.Title, () => Close(added!));
            kept.Add((tab, found));
        }
        host.ShowPanel(true);
        Show(tab);
        view.FocusList();
    }

    /// <summary>Drops everything kept, for another folder.</summary>
    public void Clear()
    {
        foreach ((ToggleButton tab, _) in kept)
        {
            view.Tabs.Remove(tab);
        }
        kept.Clear();
        Show(null);
    }

    private void Close(ToggleButton tab)
    {
        int at = kept.FindIndex(each => each.Tab == tab);
        if (at < 0)
        {
            return;
        }
        kept.RemoveAt(at);
        view.Tabs.Remove(tab);
        if (open == tab)
        {
            Show(kept.Count > 0 ? kept[Math.Min(at, kept.Count - 1)].Tab : null);
        }
    }

    private void Show(ToggleButton? tab)
    {
        open = tab;
        Found? found = kept.FirstOrDefault(each => each.Tab == tab).Found;
        if (tab is not null)
        {
            view.Tabs.Open(tab);
        }
        view.Show(found);
    }

    private async void Again()
    {
        if (kept.FirstOrDefault(each => each.Tab == open) is not { Found: { Again: { } again } found } entry)
        {
            return;
        }
        try
        {
            Found fresh = found with { Lines = await again() };
            int at = kept.FindIndex(each => each.Tab == entry.Tab);
            if (at >= 0)
            {
                kept[at] = (entry.Tab, fresh);
                if (open == entry.Tab)
                {
                    view.Show(fresh);
                }
            }
        }
        catch (Exception failed) when (failed is IOException or ArgumentException)
        {
            host.Say($"Could not search again: {failed.Message}");
        }
    }
}

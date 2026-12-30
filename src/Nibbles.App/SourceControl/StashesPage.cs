using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.SourceControl;
using Passenger.Core;

namespace Nibbles.App.SourceControl;

/// <summary>The Stashes tab, as Passenger's: the stashes, newest first, each opening to its files, over what can be done with
/// the chosen one.</summary>
internal sealed class StashesPage : DockPanel
{
    private readonly GitPanel panel;
    private readonly ListBox list = new() { SelectionMode = SelectionMode.Single, Classes = { StyleClasses.Rows } };
    private readonly EmptyState nothing = new();
    private readonly Button add = ToolButtons.Of(IconKeys.Add, "Stash changes…");
    private readonly Button diff = ToolButtons.Of(IconKeys.Diff, "Show diff");
    private readonly Button pop;
    private readonly Button apply;
    private readonly Button drop;
    private readonly Border foot;
    private readonly HashSet<string> open = [];
    private readonly Dictionary<string, IReadOnlyList<GitChange>> held = [];

    /// <summary>Set while the list is made again: for that moment nothing is chosen, and a button disabled even for a moment
    /// loses the press on it.</summary>
    private bool filling;

    public StashesPage(GitPanel panel)
    {
        this.panel = panel;
        Tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Children = { add, diff } };
        pop = Buttons.Primary("Pop", () => Pop(Front?.Stash));
        apply = Buttons.Of("Apply", () => Apply(Front?.Stash));
        drop = Buttons.Of("Drop…", () => Drop(Front?.Stash));
        foot = new Border
        {
            BorderThickness = Hairlines.Above,
            Padding = Insets.Normal,
            [DockProperty] = Dock.Bottom,
            Child = new StackPanel
            {
                Spacing = Gaps.Small,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Pop brings the chosen stash's changes back and deletes it. Apply keeps it. Drop deletes it.",
                        TextWrapping = TextWrapping.Wrap,
                        Classes = { StyleClasses.Muted, StyleClasses.Caption },
                    },
                    new WrapPanel { ItemSpacing = Gaps.Small, LineSpacing = Gaps.Small, Children = { pop, apply, drop } },
                },
            },
        };
        foot.Bind(Border.BorderBrushProperty, foot.GetResourceObservable(BrushKeys.BorderLine));
        GitPanel.Fit(list);
        Children.Add(foot);
        Children.Add(new Panel { Children = { list, nothing } });

        add.Click += (_, _) => panel.Stash();
        diff.Click += (_, _) => Act();
        list.SelectionChanged += (_, _) => Enable();
        ListKeys.Act(list, new ListActs { Enter = Act, Click = Act, Remove = () => Drop(Front?.Stash), Keys = Keys });
        OfferMenu();
    }

    /// <summary>The tab's buttons, which stand beside the tabs.</summary>
    public Control Tools { get; }

    private Entry? Front => (list.SelectedItem as ListBoxItem)?.Tag as Entry;

    /// <summary>Drops what was read of another repository.</summary>
    public void Forget()
    {
        open.Clear();
        held.Clear();
    }

    public void Show()
    {
        Entry? was = Front;
        filling = true;
        list.Items.Clear();
        foreach (GitStash saved in panel.Saved)
        {
            bool opened = open.Contains(saved.Commit);
            ListBoxItem head = Add(new Entry(saved, null), ListRow.Tree(opened, null, null, saved.Title, saved.When));
            Tips.Text(head, $"{saved.Name}: {saved.Message}");
            if (!opened)
            {
                continue;
            }
            if (!held.TryGetValue(saved.Commit, out IReadOnlyList<GitChange>? files))
            {
                Add(new Entry(saved, null), ListRow.Tree(null, null, null, "Reading…", level: 1));
                continue;
            }
            foreach (GitChange change in files)
            {
                string name = change.Path[(change.Path.LastIndexOf('/') + 1)..];
                ListBoxItem item = Add(new Entry(saved, change), ListRow.Tree(null, null, FileLook.File(change.Path), name,
                    GitPanel.Folder(change), level: 1, GitPanel.Letter(change), detailIsPath: true));
                Tips.Text(item, change.Path);
            }
        }
        // The row that was chosen, or the newest stash: what the buttons act on.
        list.SelectedItem = list.Items.OfType<ListBoxItem>().FirstOrDefault(item => item.Tag is Entry entry && entry.Stash.Commit == was?.Stash.Commit && entry.File == was.File)
            ?? list.Items.OfType<ListBoxItem>().FirstOrDefault();
        bool any = panel.Saved.Count > 0;
        foot.IsVisible = any;
        nothing.IsVisible = !any;
        nothing.Say("No stashes.", "Stash Changes…", panel.HasChanges ? panel.Stash : null);
        filling = false;
        Enable();

        ListBoxItem Add(Entry entry, Control row)
        {
            ListBoxItem item = new() { Content = row, Tag = entry };
            list.Items.Add(item);
            return item;
        }
    }

    public void Enable()
    {
        if (filling)
        {
            return;
        }
        add.IsEnabled = !panel.Busy && panel.HasChanges;
        diff.IsEnabled = Front?.File is not null;
        pop.IsEnabled = apply.IsEnabled = drop.IsEnabled = !panel.Busy && Front is not null;
    }

    private void Act()
    {
        if (Front is not { } entry)
        {
            return;
        }
        if (entry.File is { } change)
        {
            panel.ShowStashDiff(entry.Stash, change);
        }
        else
        {
            Fold(entry.Stash, !open.Contains(entry.Stash.Commit));
        }
    }

    private void Fold(GitStash saved, bool opened)
    {
        if (opened)
        {
            open.Add(saved.Commit);
            UnawaitedWork.Observe(ReadFilesAsync(saved));
        }
        else
        {
            open.Remove(saved.Commit);
        }
        Show();
    }

    /// <summary>Left and Right close and open a stash.</summary>
    private bool Keys(KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.None && e.Key is Key.Left or Key.Right && Front is { File: null } entry
            && open.Contains(entry.Stash.Commit) == (e.Key == Key.Left))
        {
            Fold(entry.Stash, e.Key == Key.Right);
            list.Focus();
            return true;
        }
        return false;
    }

    private async Task ReadFilesAsync(GitStash saved)
    {
        if (panel.Repository is not { } repository || held.ContainsKey(saved.Commit))
        {
            return;
        }
        // What an earlier try came to is not left over this one's answer.
        panel.Told(null);
        try
        {
            held[saved.Commit] = await repository.StashFilesAsync(saved);
        }
        catch (GitEndedException ended)
        {
            // Not kept as holding nothing: it closes again, and opening it reads it again.
            open.Remove(saved.Commit);
            panel.Fail(ended.Message);
            Show();
            return;
        }
        catch (GitException failed)
        {
            held[saved.Commit] = [];
            panel.Fail(failed.Message);
        }
        if (open.Contains(saved.Commit))
        {
            Show();
        }
    }

    private void Pop(GitStash? saved)
    {
        if (saved is not null)
        {
            panel.Do(GitJob.Pop(saved));
        }
    }

    private void Apply(GitStash? saved)
    {
        if (saved is not null)
        {
            panel.Do(GitJob.Of("Applying…", repository => repository.ApplyAsync(saved), changesFiles: true));
        }
    }

    private async void Drop(GitStash? saved)
    {
        if (saved is not null && !panel.Busy && await panel.Confirm($"Delete the stash \"{saved.Title}\"? Its changes will be lost.", "Delete", null))
        {
            open.Remove(saved.Commit);
            panel.Do(GitJob.Of("Dropping…", repository => repository.DropAsync(saved)));
        }
    }

    private void OfferMenu()
    {
        ContextMenu menu = new();
        menu.Opening += (_, e) =>
        {
            if (Front is not { } entry)
            {
                e.Cancel = true;
                return;
            }
            menu.Items.Clear();
            menu.Items.Add(ListMenus.Item("Pop", () => Pop(entry.Stash), enabled: !panel.Busy));
            menu.Items.Add(ListMenus.Item("Apply", () => Apply(entry.Stash), enabled: !panel.Busy));
            menu.Items.Add(ListMenus.Remove("Drop…", () => Drop(entry.Stash)));
        };
        list.ContextMenu = menu;
    }

    /// <summary>What a row is: a stash, or a file one holds.</summary>
    private sealed record Entry(GitStash Stash, GitChange? File);
}

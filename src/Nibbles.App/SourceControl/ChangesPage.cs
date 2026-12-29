using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Nibbles.Core.Files;
using Nibbles.Core.SourceControl;

namespace Nibbles.App.SourceControl;

/// <summary>The Changes tab: the changed files as one list with a tick box each, new files among them (unticked, as they are
/// not tracked yet), over the commit's message and buttons. Commit takes the ticked files. While Git's index holds changes (a
/// merge, or something staged outside this list) the list is of what is staged and what is not, a box stages or unstages,
/// and Commit takes the index.</summary>
internal sealed class ChangesPage : DockPanel
{
    /// <summary>The earlier messages offered, and how much of each one's first line.</summary>
    private const int MostMessages = 20, MostMessage = 60;

    private readonly GitPanel panel;
    private readonly ListBox list = new() { SelectionMode = SelectionMode.Multiple, Classes = { StyleClasses.Rows } };
    private readonly EmptyState nothing = new();
    private readonly Button rollback = ToolButtons.Of(IconKeys.Rollback, "Discard changes");
    private readonly Button diff = ToolButtons.Of(IconKeys.Diff, "Show diff");
    private readonly Button group = ToolButtons.Of(IconKeys.GroupBy, "Group by");
    private readonly CheckBox amend = FormRows.Option("Amend");
    private readonly CheckBox signOff = FormRows.Option("Sign-off");
    private readonly Button history = ToolButtons.Of(IconKeys.History, "Earlier commit messages");
    private readonly TextBox message = new()
    {
        AcceptsReturn = true,
        TextWrapping = TextWrapping.Wrap,
        MinHeight = Sizes.CommitMessage,
        MaxHeight = Sizes.TextAreaMost,
        PlaceholderText = "Message (Ctrl+Enter to commit)",
    };

    private readonly SplitButton commit;

    /// <summary>The ticks a person has set, by path; a file not here is ticked unless it is new.</summary>
    private readonly Dictionary<string, bool> ticks = new(StringComparer.Ordinal);

    private readonly HashSet<string> closed = new(StringComparer.Ordinal);
    private readonly List<(CheckBox Box, ChangeNode Node)> boxes = [];

    /// <summary>The last commit's message while Amend has put it in the box.</summary>
    private string? filled;

    /// <summary>Set while the list is made again: for that moment nothing is chosen, and a button disabled even for a moment
    /// loses the press on it.</summary>
    private bool filling;

    public ChangesPage(GitPanel panel)
    {
        this.panel = panel;
        Tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gaps.Hair, Children = { rollback, diff, group } };
        commit = Buttons.PrimarySplit("Commit", () => Commit(push: false), ("Commit", () => Commit(push: false)), ("Commit and Push", () => Commit(push: true)));

        DockPanel.SetDock(history, Dock.Right);
        StackPanel options = new() { Orientation = Orientation.Horizontal, Spacing = Gaps.Wide, Children = { amend, signOff } };
        Border form = new()
        {
            BorderThickness = Hairlines.Above,
            Padding = Insets.Normal,
            [DockProperty] = Dock.Bottom,
            Child = new StackPanel
            {
                Spacing = Gaps.Small,
                Children =
                {
                    new DockPanel { Children = { history, options } },
                    message,
                    new WrapPanel { ItemSpacing = Gaps.Small, LineSpacing = Gaps.Small, Children = { commit } },
                },
            },
        };
        form.Bind(Border.BorderBrushProperty, form.GetResourceObservable(BrushKeys.BorderLine));
        GitPanel.Fit(list);
        nothing.Say("No changes.");
        Children.Add(form);
        Children.Add(new Panel { Children = { list, nothing } });

        rollback.Click += (_, _) => panel.Discard(Discardable());
        diff.Click += (_, _) => Open(Front);
        group.Click += (_, _) => ShowGrouping();
        history.Click += (_, _) => ShowMessages();
        amend.IsCheckedChanged += (_, _) => Amend();
        signOff.IsCheckedChanged += (_, _) => panel.Chose();
        message.TextChanged += (_, _) => Enable();
        message.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control)
            {
                e.Handled = true;
                Commit(push: false);
            }
        }, RoutingStrategies.Tunnel);
        // One click, or Enter, shows a file's changes, and opens or closes a group or folder.
        ListKeys.Act(list, new ListActs { Enter = Act, Click = Act, Keys = Keys });
        list.SelectionChanged += (_, _) => Enable();
        OfferMenu();
    }

    /// <summary>The tab's buttons, which stand beside the tabs.</summary>
    public Control Tools { get; }

    public bool SignOff
    {
        get => signOff.IsChecked == true;
        set => signOff.IsChecked = value;
    }

    private ChangeNode? Front => (list.SelectedItem as ListBoxItem)?.Tag as ChangeNode;

    private IEnumerable<ChangeNode> Chosen => list.SelectedItems!.OfType<ListBoxItem>().Select(item => (ChangeNode)item.Tag!);

    private bool Indexed => panel.Status?.Staged.Count > 0;

    /// <summary>Drops what was chosen for another repository.</summary>
    public void Forget()
    {
        ticks.Clear();
        closed.Clear();
        message.Text = string.Empty;
        filled = null;
        amend.IsChecked = false;
    }

    public void Show()
    {
        HashSet<string> selected = [.. Chosen.Select(node => node.Key)];
        Vector scrolled = list.Scroll?.Offset ?? default;
        filling = true;
        list.Items.Clear();
        boxes.Clear();
        if (panel.Status is { } status)
        {
            foreach (ChangeNode node in ChangeTree.Of(status, panel.ByFolder, closed))
            {
                ListBoxItem item = Row(node);
                list.Items.Add(item);
                if (selected.Contains(node.Key))
                {
                    list.SelectedItems!.Add(item);
                }
            }
        }
        nothing.IsVisible = list.ItemCount == 0;
        list.Scroll?.Offset = scrolled;
        filling = false;
        Enable();
    }

    public void Enable()
    {
        if (filling)
        {
            return;
        }
        rollback.IsEnabled = !panel.Busy && Discardable() is { Count: > 0 } files && files.All(Git.CanDiscard);
        diff.IsEnabled = Front?.File is not null;
        commit.IsEnabled = CanCommit();
    }

    private bool CanCommit() => !panel.Busy && panel.Status is { } status && !string.IsNullOrWhiteSpace(message.Text)
        && status.Unstaged.All(change => change.Letter != '!')
        && (Indexed || amend.IsChecked == true || status.Unstaged.Any(Ticked));

    private bool Ticked(GitChange change) => ticks.TryGetValue(change.Path, out bool ticked) ? ticked : change.Letter != 'U';

    /// <summary>What a row's box shows: whether all, none or some of its files are taken.</summary>
    private bool? State(ChangeNode node)
    {
        if (node.Group != ChangeGroup.Changes)
        {
            return node.Group == ChangeGroup.Staged;
        }
        int taken = node.Files.Count(Ticked);
        return taken == node.Files.Count ? true : taken == 0 ? false : null;
    }

    private ListBoxItem Row(ChangeNode node)
    {
        CheckBox? box = null;
        if (node.Group != ChangeGroup.Conflicts)
        {
            box = ListRow.Check();
            box.IsChecked = State(node);
            box.Click += (_, _) => Flip([node]);
            boxes.Add((box, node));
        }
        ListBoxItem item = new()
        {
            Tag = node,
            Content = node.File is { } change
                ? ListRow.Tree(null, box, FileLook.File(change.Path), node.Name, panel.ByFolder ? null : GitPanel.Folder(change),
                    node.Depth, GitPanel.Letter(change), detailIsPath: true)
                : ListRow.Tree(node.Open, box, node.Depth == 0 ? null : FileLook.Folder(node.Open), node.Name,
                    node.Depth == 0 ? $"{node.Files.Count}" : null, node.Depth),
        };
        if (node.File is { } file)
        {
            Tips.Text(item, file.OldPath is null ? file.Path : $"{file.OldPath} → {file.Path}");
        }
        return item;
    }

    /// <summary>Ticks every file of these rows, or unticks them where all are ticked; with an index, stages or unstages.</summary>
    private void Flip(IReadOnlyList<ChangeNode> nodes)
    {
        ChangeNode[] boxed = [.. nodes.Where(node => node.Group != ChangeGroup.Conflicts)];
        if (boxed.Length == 0)
        {
            return;
        }
        ChangeGroup side = boxed[0].Group;
        GitChange[] files = [.. boxed.Where(node => node.Group == side).SelectMany(node => node.Files).Distinct()];
        if (side == ChangeGroup.Changes)
        {
            bool take = !files.All(Ticked);
            foreach (GitChange change in files)
            {
                ticks[change.Path] = take;
            }
        }
        else
        {
            panel.Do(side == ChangeGroup.Staged ? Unstaging(files) : Staging(files));
        }
        foreach ((CheckBox box, ChangeNode node) in boxes)
        {
            box.IsChecked = State(node);
        }
        Enable();
    }

    private static GitJob Staging(GitChange[] files) => GitJob.Briefly("Staging…", repository => repository.StageAsync(files));

    private static GitJob Unstaging(GitChange[] files) => GitJob.Briefly("Unstaging…", repository => repository.UnstageAsync(files));

    private void Act()
    {
        if (Front is { File: null } node)
        {
            Fold(node, !node.Open);
        }
        else
        {
            Open(Front);
        }
    }

    private void Open(ChangeNode? node)
    {
        if (node?.File is { } change)
        {
            panel.ShowDiff(change, node.Group == ChangeGroup.Staged);
        }
    }

    private void Fold(ChangeNode node, bool open)
    {
        if (open)
        {
            closed.Remove(node.Key);
        }
        else
        {
            closed.Add(node.Key);
        }
        Show();
    }

    /// <summary>Space ticks the chosen rows; Left and Right close and open a group or folder.</summary>
    private bool Keys(KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }
        if (e.Key == Key.Space)
        {
            Flip([.. Chosen]);
            return true;
        }
        if (e.Key is Key.Left or Key.Right && Front is { File: null } node && node.Open == (e.Key == Key.Left))
        {
            Fold(node, e.Key == Key.Right);
            list.Focus();
            return true;
        }
        return false;
    }

    /// <summary>The chosen rows' files that are not staged.</summary>
    private List<GitChange> Discardable() =>
        [.. Chosen.Where(node => node.Group is ChangeGroup.Changes or ChangeGroup.Unstaged).SelectMany(node => node.Files).Distinct()];

    /// <summary>The right-click menu, for the rows chosen (a right-click outside them chooses its own row first): what shows
    /// one file acts on the row in front, the rest on every file of the rows on its side.</summary>
    private void OfferMenu()
    {
        ContextMenu menu = new();
        menu.Opening += (_, e) =>
        {
            if (Front is not { } front)
            {
                e.Cancel = true;
                return;
            }
            bool staged = front.Group == ChangeGroup.Staged;
            GitChange[] files = [.. Chosen.Where(node => (node.Group == ChangeGroup.Staged) == staged).SelectMany(node => node.Files).Distinct()];
            GitChange? file = front.File;
            menu.Items.Clear();
            menu.Items.Add(ListMenus.Item("Open Changes", () => Open(front), enabled: file is not null));
            menu.Items.Add(ListMenus.Item("Open File", () => panel.OpenFile(file!), enabled: file is not null && file.Letter != 'D'));
            menu.Items.Add(new Separator());
            if (staged)
            {
                menu.Items.Add(ListMenus.Item("Unstage Changes", () => panel.Do(Unstaging(files)), enabled: !panel.Busy));
            }
            else
            {
                menu.Items.Add(ListMenus.Item("Stage Changes", () => panel.Do(Staging(files)), enabled: !panel.Busy));
                menu.Items.Add(ListMenus.Item("Discard Changes…", () => panel.Discard(files), enabled: !panel.Busy && files.All(Git.CanDiscard)));
                // Only a file Git does not track yet: a rule does nothing for one it does.
                menu.Items.Add(ListMenus.Item("Add to .gitignore", () => panel.Do(GitJob.Ignore(files)),
                    enabled: !panel.Busy && files.All(change => change.Letter == 'U')));
            }
            menu.Items.Add(new Separator());
            menu.Items.Add(ListMenus.Item("Copy Path", () => panel.CopyPath(file!), enabled: file is not null));
            menu.Items.Add(ListMenus.Item(FileManager.Words, () => panel.Reveal(file!), enabled: file is not null && file.Letter != 'D'));
        };
        list.ContextMenu = menu;
    }

    private void ShowGrouping()
    {
        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedRight };
        menu.Items.Add(ListMenus.Toggle("Directory", panel.ByFolder, () => panel.ByFolder = !panel.ByFolder));
        menu.ShowAt(group);
    }

    private async void ShowMessages()
    {
        if (panel.Repository is not { } repository)
        {
            return;
        }
        MenuFlyout menu = new() { Placement = PlacementMode.TopEdgeAlignedRight };
        IReadOnlyList<string> messages = [];
        try
        {
            messages = await repository.MessagesAsync(MostMessages);
        }
        catch (GitException failed)
        {
            // Said where the messages would be.
            menu.Items.Add(ListMenus.Item(failed.Message, () => { }, enabled: false));
        }
        foreach (string earlier in messages.Distinct())
        {
            string line = earlier.Split('\n')[0].Trim();
            line = line.Length > MostMessage ? line[..MostMessage] + "…" : line;
            // An underscore marks a menu's access key unless doubled.
            menu.Items.Add(ListMenus.Item(line.Replace("_", "__", StringComparison.Ordinal), () => message.Text = earlier));
        }
        if (menu.Items.Count == 0)
        {
            menu.Items.Add(ListMenus.Item("No commits yet", () => { }, enabled: false));
        }
        menu.ShowAt(history);
    }

    /// <summary>Amend puts the last commit's message in an empty box, and takes it out again untouched.</summary>
    private async void Amend()
    {
        Enable();
        if (amend.IsChecked != true)
        {
            if (filled is not null && message.Text == filled)
            {
                message.Text = string.Empty;
            }
            filled = null;
            return;
        }
        if (!string.IsNullOrWhiteSpace(message.Text) || panel.Repository is not { } repository)
        {
            return;
        }
        IReadOnlyList<string> last;
        try
        {
            last = await repository.MessagesAsync(1);
        }
        catch (GitException failed)
        {
            panel.Fail(failed.Message);
            return;
        }
        if (last.Count > 0 && amend.IsChecked == true && string.IsNullOrWhiteSpace(message.Text))
        {
            message.Text = filled = last[0];
        }
    }

    /// <summary>The Commit and Push command: commits and pushes where <see cref="CanCommit"/> holds; else the message box is
    /// focused, for what is missing.</summary>
    internal void CommitAndPush()
    {
        if (CanCommit())
        {
            Commit(push: true);
        }
        else
        {
            message.Focus();
        }
    }

    private async void Commit(bool push)
    {
        if (!CanCommit() || panel.Status is not { } status)
        {
            return;
        }
        string text = message.Text!.Trim();
        bool amending = amend.IsChecked == true;
        bool signing = SignOff;
        bool indexed = Indexed;
        GitChange[] files = [.. status.Unstaged.Where(Ticked)];
        Git? worked = null;
        GitDone committed = await panel.Run(GitJob.Commit((repository, stop) =>
        {
            worked = repository;
            return indexed
                ? repository.CommitAsync(text, amending, signing, stop)
                : repository.CommitFilesAsync(files, text, amending, signing, stop);
        }));
        if (!committed.Succeeded)
        {
            return;
        }
        if (message.Text?.Trim() == text)
        {
            message.Text = string.Empty;
        }
        // With another folder open by now, these are what was chosen for that one.
        if (worked is not null && panel.Repository is { } now && Paths.Same(now.Root, worked.Root))
        {
            filled = null;
            amend.IsChecked = false;
            ticks.Clear();
        }
        if (!push)
        {
            return;
        }
        // A stop that came too late for the commit still holds for the push.
        if (committed.Stopped)
        {
            panel.Told(GitWords.CommittedNotPushed);
        }
        else
        {
            // Another folder may have been opened while the commit ran: what is pushed is what was committed.
            await panel.Run(GitJob.Push(status) with { For = worked });
        }
    }
}

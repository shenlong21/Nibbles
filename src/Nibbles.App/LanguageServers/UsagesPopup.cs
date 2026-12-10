using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Nibbles.App.Results;
using Nibbles.Core.Files;
using Nibbles.Core.Text;

namespace Nibbles.App.LanguageServers;

/// <summary>Find Usages, as a popup over the window (Passenger's Show Usages): "Usages of {word}" with how many it found, a
/// field that narrows them by a file's name or the line's code, and each usage as Find in Files' row. Enter or a click goes
/// there; the link, or Find Usages' own keys pressed again (the window hears them), keeps them in the Find window.</summary>
internal sealed class UsagesPopup : PopupBox
{
    private readonly IReadOnlyList<SearchLine> lines;
    private readonly string folder;
    private readonly TextBox narrow = SearchBox.InPopup("Usages", "A file's name or code");
    private readonly ListBox list = new() { MaxHeight = Sizes.ListMost, Background = Brushes.Transparent, Classes = { StyleClasses.Rows } };

    /// <param name="word">What the usages are of, in the title.</param>
    /// <param name="folder">The open folder, from which each row's path is told.</param>
    /// <param name="lines">The usages, in the order they are shown.</param>
    public UsagesPopup(string word, string folder, IReadOnlyList<SearchLine> lines) : base($"Usages of {word}", PopupFrame.Wide)
    {
        this.folder = folder;
        this.lines = lines;
        Body = new StackPanel { Spacing = Gaps.Tight, Margin = Insets.Small, Children = { narrow, list } };
        Title.Link(ResultsController.OpenInFindWindow, "Keeps the usages in the Find window", Shortcuts.FindUsages, Keep);
        list.ItemTemplate = new FuncDataTemplate<SearchLine>((line, _) => line is null ? new Panel() : FoundText.UsageRow(line, this.folder));
        ListKeys.Act(list, new ListActs { Enter = Choose, Click = Choose });
        ListKeys.Search(narrow, list, Choose);
        narrow.TextChanged += (_, _) => Filter();
        Filter();
    }

    /// <summary>Raised with the usage to go to.</summary>
    public event Action<SearchLine>? Chosen;

    /// <summary>Raised to keep every usage in the Find window.</summary>
    public event Action? Kept;

    /// <summary>Keeps every usage in the Find window; the window's Find Usages, pressed again, asks for it.</summary>
    public void Keep() => Kept?.Invoke();

    /// <summary>The usages as they are shown now: all of them, or those the field leaves.</summary>
    public IReadOnlyList<SearchLine> Shown => list.ItemsSource as IReadOnlyList<SearchLine> ?? lines;

    /// <summary>Puts the keys in the field.</summary>
    public void Begin() => Avalonia.Threading.Dispatcher.UIThread.Post(() => narrow.Focus());

    protected override void Choose()
    {
        if (list.SelectedItem is SearchLine line)
        {
            Chosen?.Invoke(line);
        }
    }

    private void Filter()
    {
        string text = narrow.Text?.Trim() ?? string.Empty;
        IReadOnlyList<SearchLine> shown = text.Length == 0
            ? lines
            : [.. lines.Where(line => Path.GetFileName(line.File).Contains(text, StringComparison.OrdinalIgnoreCase)
                || line.Text.Contains(text, StringComparison.OrdinalIgnoreCase))];
        list.ItemsSource = shown;
        list.SelectedIndex = shown.Count > 0 ? 0 : -1;
        Title.Found = Plurals.Of(shown.Count, "usage", "usages");
        Title.LinkEnabled = lines.Count > 0;
    }
}

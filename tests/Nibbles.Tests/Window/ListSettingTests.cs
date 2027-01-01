using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Nibbles.Core.Preferences;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A settings row that lists things kept elsewhere (<see cref="ListSetting{T}"/>), with a list of the test's own.</summary>
public sealed class ListSettingTests
{
    private const string Long = @"C:\Users\somebody\Documents\work\a-very-long-folder-name-indeed\and-another-one-below-it\yet-more-levels\of-folders\the-project-itself";

    private sealed class Kept
    {
        public bool Wrap { get; set; }

        public string? Name { get; set; }
    }

    /// <summary>The things kept elsewhere: names, each with a button that takes it away.</summary>
    private sealed class Things
    {
        private event Action? Changed;

        public List<string> Names { get; } = [];

        public List<string> Pressed { get; } = [];

        public int Listening { get; private set; }

        /// <summary>What a button does besides saying it was pressed; it takes its entry away unless told otherwise.</summary>
        public Func<object, string, Task>? Does { get; set; }

        public IReadOnlyList<ListedEntry> Entries() => [.. Names.Select(name => new ListedEntry(name, "A detail of it", "Forget", async button =>
        {
            Pressed.Add(name);
            if (Does is not null)
            {
                await Does(button, name);
            }
            Remove(name);
        }))];

        public IDisposable Listen(Action changed)
        {
            Changed += changed;
            Listening++;
            return new Stop(() =>
            {
                Changed -= changed;
                Listening--;
            });
        }

        public void Add(string name)
        {
            Names.Add(name);
            Changed?.Invoke();
        }

        public void Remove(string name)
        {
            Names.Remove(name);
            Changed?.Invoke();
        }

        private sealed class Stop(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    private sealed record Open(OptionPages<Kept> Options, DialogWindow Dialog, Things Things, ListSetting<Kept> Setting) : IDisposable
    {
        public OptionRow Row => Options.RowOf(Setting)!;

        public List<Button> Buttons => [.. Row.Editor.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible)];

        public List<string?> Words => [.. Row.Editor.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];

        public object? Focused => Dialog.FocusManager?.GetFocusedElement();

        public void Dispose() => Dialog.Close();
    }

    private static async Task<Open> Opened(ThemeVariant? variant = null, double width = PopupFrame.Widest, params string[] names)
    {
        Things things = new();
        things.Names.AddRange(names);
        ListSetting<Kept> list = new("Things", things.Entries, "No folders are listed", things.Listen,
            new("general", "Trusted folders", "The folders you have answered for.", "allowed permission"));
        ToggleSetting<Kept> wrap = new(nameof(Kept.Wrap), s => s.Wrap, (s, v) => s.Wrap = v, new("general", "Word wrap", null, "soft"));
        TextSetting<Kept> name = new(nameof(Kept.Name), s => s.Name, (s, v) => s.Name = v, new("other", "Name", null, "called"));
        OptionPages<Kept> options = new(new([new("general", "General"), new("other", "Other")]), new([wrap, list, name]), new Kept());
        DialogWindow dialog = new("Settings", width, Sizes.DialogTall) { Content = options };
        if (variant is not null)
        {
            dialog.RequestedThemeVariant = variant;
        }
        dialog.Show();
        await Headless.Pass(TimeSpan.FromMilliseconds(150));
        return new(options, dialog, things, list);
    }

    private static Task Pass() => Headless.Pass(TimeSpan.FromMilliseconds(100));

    private static async Task Key(DialogWindow dialog, PhysicalKey key)
    {
        dialog.KeyPressQwerty(key, RawInputModifiers.None);
        dialog.KeyReleaseQwerty(key, RawInputModifiers.None);
        await Pass();
    }

    /// <summary>The middle of a text's first line, from the window's top.</summary>
    private static double FirstLine(TextBlock text, DialogWindow dialog) =>
        text.TranslatePoint(default, dialog)!.Value.Y + (text.TextLayout.TextLines[0].Height / 2);

    private static void AssertLevel(Open open, string first) => Assert.Equal(
        FirstLine(open.Row.Label, open.Dialog),
        FirstLine(open.Row.Editor.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == first), open.Dialog),
        1.0);

    private static void AssertInside(Open open)
    {
        Rect list = new(open.Row.Editor.TranslatePoint(default, open.Dialog)!.Value, open.Row.Editor.Bounds.Size);
        Assert.True(list.Right <= open.Dialog.ClientSize.Width);
        foreach (Button button in open.Buttons)
        {
            Rect at = new(button.TranslatePoint(default, open.Dialog)!.Value, button.Bounds.Size);
            Assert.True(at.Right <= list.Right + 0.5 && at.Width >= button.DesiredSize.Width - button.Margin.Left - 0.5, $"{at} is not inside {list}");
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task The_entries_stand_in_the_row_with_the_label_level_and_a_long_path_inside_the_page(string look) => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        ThemeVariant variant = look == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        foreach ((double width, string size) in new[] { (PopupFrame.Widest, "wide"), (PopupFrame.Narrow + Sizes.PagesColumn, "narrow") })
        {
            using Open open = await Opened(variant, width, Long, @"C:\work\short", @"C:\work\third");

            Assert.Equal(["Word wrap", "Trusted folders"], open.Options.Shown);
            Assert.Equal([Long, "Forget", "A detail of it"], open.Words.Take(3));
            Assert.Equal(3, open.Buttons.Count);
            Assert.False(open.Row.Reset.IsVisible);
            Assert.DoesNotContain(open.Row.Editor.GetVisualDescendants(), v => v is ScrollViewer);
            AssertInside(open);
            if (!open.Row.IsStacked)
            {
                AssertLevel(open, Long);
            }
            Rig.Shot(open.Dialog, $"list-setting-{size}-{look}");

            open.Things.Remove(Long);
            await Pass();
            if (!open.Row.IsStacked)
            {
                AssertLevel(open, @"C:\work\short");
            }
            Rig.Shot(open.Dialog, $"list-setting-short-{size}-{look}");
        }
    });

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public Task An_empty_list_says_so_level_with_its_label(string look) => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened(look == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light);

        Assert.Equal(["No folders are listed"], open.Words);
        Assert.Empty(open.Buttons);
        Assert.False(open.Row.IsStacked);
        AssertLevel(open, "No folders are listed");
        Rig.Shot(open.Dialog, $"list-setting-none-{look}");
    });

    [Fact]
    public Task A_change_while_the_page_is_open_shows_at_once_from_any_thread() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened();

        open.Things.Add("one");
        await Pass();
        Assert.Contains("one", open.Words);
        Assert.DoesNotContain("No folders are listed", open.Words);

        await Task.Run(() => open.Things.Add("two"));
        await Pass();
        Assert.Contains("two", open.Words);

        open.Things.Remove("one");
        open.Things.Remove("two");
        await Pass();
        Assert.Equal(["No folders are listed"], open.Words);
    });

    [Fact]
    public Task A_button_calls_its_own_entry_and_is_given_to_it() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened(names: ["one", "two", "three"]);
        object? given = null;
        open.Things.Does = (button, _) =>
        {
            given = button;
            return Task.CompletedTask;
        };
        Button second = open.Buttons[1];

        Rig.Press(open.Dialog, second.TranslatePoint(new Point(second.Bounds.Width / 2, second.Bounds.Height / 2), open.Dialog)!.Value);
        await Pass();

        Assert.Equal(["two"], open.Things.Pressed);
        Assert.Same(second, given);
        Assert.Equal(["one", "three"], open.Things.Names);
        Assert.Equal(2, open.Buttons.Count);
    });

    [Fact]
    public Task The_keyboard_reaches_and_presses_a_button_and_stays_in_the_list_after_its_entry_goes() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened(names: ["one", "two", "three"]);
        open.Row.Editor.Focus();
        await Key(open.Dialog, PhysicalKey.Tab);
        Assert.Same(open.Buttons[0], open.Focused);
        await Key(open.Dialog, PhysicalKey.Tab);
        Assert.Same(open.Buttons[1], open.Focused);

        await Key(open.Dialog, PhysicalKey.Space);
        Assert.Equal(["two"], open.Things.Pressed);
        // The one that now stands where it did.
        Assert.Same(open.Buttons[1], open.Focused);

        await Key(open.Dialog, PhysicalKey.Enter);
        Assert.Equal(["two", "three"], open.Things.Pressed);
        Assert.Same(open.Buttons[0], open.Focused);

        // An entry that comes before leaves the keys on the one they were on.
        open.Things.Names.Insert(0, "zero");
        open.Things.Add("four");
        await Pass();
        Assert.Same(open.Buttons[1], open.Focused);

        open.Things.Remove("zero");
        open.Things.Remove("four");
        await Pass();
        await Key(open.Dialog, PhysicalKey.Space);
        Assert.Empty(open.Things.Names);
        Assert.Same(open.Row.Editor, open.Focused);
    });

    [Fact]
    public Task The_keys_come_back_to_the_list_where_what_a_button_opened_left_them_nowhere() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened(names: ["one", "two"]);
        open.Things.Does = async (_, _) =>
        {
            open.Dialog.FocusManager!.Focus(null);
            await Task.Yield();
        };
        open.Buttons[0].Focus(NavigationMethod.Tab);

        await Key(open.Dialog, PhysicalKey.Space);

        Assert.Same(open.Buttons[0], open.Focused);
    });

    [Fact]
    public Task The_settings_search_finds_the_row_by_its_words() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        using Open open = await Opened(names: ["one"]);
        foreach (string query in new[] { "trusted folders", "answered for", "permission" })
        {
            open.Options.Show("other");
            open.Options.Query = query;
            await Pass();
            Assert.Equal(["Trusted folders"], open.Options.Shown);
            Assert.Contains("one", open.Words);
        }
    });

    [Fact]
    public Task The_row_listens_only_while_it_is_shown() => Headless.Run(async () =>
    {
        using Rig rig = Rig.Empty();
        Open open = await Opened(names: ["one"]);
        Assert.Equal(1, open.Things.Listening);

        open.Options.Show("other");
        await Pass();
        Assert.Equal(0, open.Things.Listening);

        // What changed meanwhile shows when the page comes back.
        open.Things.Add("two");
        open.Options.Show("general");
        await Pass();
        Assert.Equal(1, open.Things.Listening);
        Assert.Contains("two", open.Words);

        open.Options.Query = "word wrap";
        await Pass();
        Assert.Equal(0, open.Things.Listening);

        open.Options.Query = string.Empty;
        await Pass();
        open.Dialog.Close();
        await Pass();
        Assert.Equal(0, open.Things.Listening);
    });
}

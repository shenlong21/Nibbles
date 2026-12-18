using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Nibbles.App;
using Nibbles.Core.Text;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Text;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A file read from a server is an editor tab with no file on this disk: what it never does by itself, and what it
/// writes when asked (R6's tab, R7's no autosave, R17's untidied bytes).</summary>
public sealed class RemoteTabTests
{
    private const string Key = "sftp://user@host/etc/nginx/nginx.conf";

    private static EditorTab Remote(string text, string name = "nginx.conf", Encoding? encoding = null) =>
        EditorTab.OpenRemote(name, Key, $"{name} — user@host", text, encoding ?? new UTF8Encoding(false), 14);

    /// <summary>The tab in a window of its own, with a second control to take the focus away from the editor.</summary>
    private static async Task<(Avalonia.Controls.Window Window, TextBox Other)> Show(EditorTab tab)
    {
        // The fonts and colours the editor takes from the theme, as the window loads them.
        Themes.Load();
        Settings.Load().ApplyTheme(Application.Current!);
        TextBox other = new();
        Avalonia.Controls.Window window = new()
        {
            Width = 800,
            Height = 500,
            Content = new DockPanel { Children = { Docked(other), tab.View } },
        };
        window.Show();
        await Headless.Until(() => tab.Editor.Bounds.Height > 0, "the editor to show");
        tab.Editor.Focus();
        return (window, other);
    }

    private static TextBox Docked(TextBox box)
    {
        DockPanel.SetDock(box, Dock.Bottom);
        return box;
    }

    [Fact]
    public Task The_title_tip_colours_and_kind_come_from_the_remote_name() => Headless.Run(async () =>
    {
        EditorTab tab = Remote("a: 1\n", "config.yaml");
        (Avalonia.Controls.Window window, _) = await Show(tab);

        try
        {
            Assert.True(tab.IsRemote);
            Assert.Equal("config.yaml — user@host", tab.Title);
            Assert.Equal("config.yaml", tab.Name);
            Assert.Equal(Key, tab.Path);
            Assert.Equal(FileLook.File("config.yaml").Tint, tab.Tint);
            Assert.Equal(FileLook.File("config.yaml").Glyph.ToString(), tab.Glyph.ToString());
            Assert.Equal("UTF-8", tab.EncodingName);
            Assert.False(tab.Dirty);

            tab.Refuse("You may not write config.yaml.");
            Assert.Equal("config.yaml — user@host ⚠", tab.Title);
            tab.MarkSaved();
            Assert.Equal("config.yaml — user@host", tab.Title);

            Assert.True(Remote("# hi\n", "README.md").IsMarkdown);
            Assert.False(tab.IsMarkdown);
            Rig.Shot(window, "remote-tab");
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task Typing_never_writes_by_itself() => Headless.Run(async () =>
    {
        EditorTab tab = Remote("one\n");
        int written = 0;
        tab.Written += (_, _) => written++;
        (Avalonia.Controls.Window window, TextBox other) = await Show(tab);

        try
        {
            window.KeyTextInput("two ");
            Assert.True(tab.Dirty, "Typing did not mark the remote tab changed.");

            // Past the autosave, and with the focus taken away, which saves a local file.
            await Headless.Pass(Timing.Autosave * 2);
            other.Focus();
            await Headless.Pass(Timing.Autosave);

            Assert.True(tab.Dirty, "The remote tab was saved by itself.");
            Assert.Equal(0, written);

            // The calls a local file answers by writing or reading its file do nothing.
            string typed = tab.Editor.Text;
            tab.Save();
            tab.CheckDisk();
            tab.Reload();
            tab.Overwrite();
            Assert.True(tab.Dirty);
            Assert.Equal(typed, tab.Editor.Text);
            Assert.Equal(0, written);
            Assert.False(File.Exists(tab.Path), "A file was made at the remote key.");
            Assert.Null(tab.Problem);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task A_remote_save_changes_only_the_edited_line() => Headless.Run(async () =>
    {
        // A UTF-8 file with a mark, CRLF endings, trailing spaces and no final newline: all that a local save would tidy.
        Encoding utf8 = new UTF8Encoding(true);
        string read = "first  \r\nsecond line  \r\nthird  ";
        EditorTab tab = Remote(read, encoding: utf8);
        tab.AskedOnSave = () => (true, true);
        (Avalonia.Controls.Window window, _) = await Show(tab);

        try
        {
            int at = read.IndexOf("second", StringComparison.Ordinal);
            tab.Editor.ApplyEdits([new TextEdit(at, "second".Length, "2nd")]);
            tab.Save();
            await Headless.Pass(TimeSpan.FromMilliseconds(50));

            string expected = read.Replace("second", "2nd", StringComparison.Ordinal);
            byte[] bytes = tab.Encoded();
            Assert.Equal(TextFile.Encode(expected, utf8), bytes);
            Assert.Equal([0xEF, 0xBB, 0xBF], bytes[..3]);
            Assert.Equal("first  \r\n2nd line  \r\nthird  ", utf8.GetString(bytes, 3, bytes.Length - 3));
        }
        finally
        {
            // A window left open when a check fails is drawn again as the run ends, which crashes the test host.
            window.Close();
        }
    });

    [Fact]
    public Task A_remote_file_of_one_long_line_opens_in_pieces_read_only() => Headless.Run(async () =>
    {
        // A JSON line a local file would lay out in lines and save so: a remote one is never reshaped.
        string line = "[" + string.Join(',', Enumerable.Repeat("1", LargeText.HugeLine / 2 + 10)) + "]";
        Assert.True(line.Length > LargeText.HugeLine);
        EditorTab tab = Remote(line, "data.json");
        (Avalonia.Controls.Window window, _) = await Show(tab);

        try
        {
            Assert.True(tab.Editor.IsReadOnly, "The long line could be edited.");
            Assert.Contains("in pieces", tab.Notice, StringComparison.Ordinal);
            Assert.Null(tab.NoticeAction);
            Assert.Throws<InvalidOperationException>(tab.Encoded);
            tab.Save();
            Assert.False(tab.Dirty);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task Renaming_a_remote_tab_changes_title_tip_and_colours() => Headless.Run(async () =>
    {
        EditorTab tab = Remote("a: 1\n", "config.yaml");
        (Avalonia.Controls.Window window, _) = await Show(tab);

        try
        {
            window.KeyTextInput("edited ");
            string typed = tab.Editor.Text;
            Assert.True(tab.Dirty);
            List<string> raised = [];
            tab.PropertyChanged += (_, e) => raised.Add(e.PropertyName!);

            Assert.Equal("yaml", Assert.Single(window.GetVisualDescendants().OfType<StickyLines>()).Language);
            string before = tab.LanguageName;
            const string NewKey = "sftp://user@host/srv/notes.json";
            tab.RenameRemote("notes.json", NewKey, "notes.json — user@host");

            Assert.Equal("notes.json", tab.Name);
            Assert.Equal(NewKey, tab.Path);
            Assert.Equal("notes.json — user@host", tab.Title);
            Assert.Equal(FileLook.File("notes.json").Tint, tab.Tint);
            Assert.Equal(FileLook.File("notes.json").Glyph.ToString(), tab.Glyph.ToString());
            Assert.False(tab.IsMarkdown);
            Assert.Equal(Nibbles.Core.Files.Languages.Of("notes.json")?.Name, tab.LanguageName);
            Assert.NotEqual(before, tab.LanguageName);
            // Coloured again by the new grammar while the window runs, as in the app.
            await Headless.Pass(TimeSpan.FromMilliseconds(100));
            Assert.Contains(nameof(EditorTab.Path), raised);
            Assert.Contains(nameof(EditorTab.Title), raised);
            Assert.Contains(nameof(EditorTab.Glyph), raised);
            Assert.Contains(nameof(EditorTab.Tint), raised);

            // The sticky lines follow the new language, and there is still one set of them.
            Assert.Equal("json", Assert.Single(window.GetVisualDescendants().OfType<StickyLines>()).Language);

            // The edits and what is unsaved stay; nothing was written.
            Assert.Equal(typed, tab.Editor.Text);
            Assert.True(tab.Dirty);
            Assert.True(tab.IsRemote);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public Task A_remote_tab_deleted_keeps_its_text_and_shows_why() => Headless.Run(async () =>
    {
        EditorTab tab = Remote("keep me\n");
        (Avalonia.Controls.Window window, _) = await Show(tab);

        try
        {
            window.KeyTextInput("more ");
            string typed = tab.Editor.Text;

            tab.Refuse("nginx.conf was deleted from the server.");

            Assert.Equal("nginx.conf was deleted from the server.", tab.Problem);
            Assert.Equal("nginx.conf — user@host ⚠", tab.Title);
            Assert.Equal(typed, tab.Editor.Text);
            Assert.True(tab.Dirty);
        }
        finally
        {
            window.Close();
        }
    });

    /// <summary>The gutter's Run strip takes room, so where the first line's text starts says whether it is there.</summary>
    private static async Task<double> TextStart(string name)
    {
        EditorTab tab = Remote("echo hi\n", name);
        (Avalonia.Controls.Window window, _) = await Show(tab);
        try
        {
            return tab.Editor.GutterPoint(0).X;
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public Task A_remote_shell_script_has_the_gutters_Run_and_other_remote_files_do_not() => Headless.Run(async () =>
    {
        double script = await TextStart("deploy.sh");
        double config = await TextStart("nginx.conf");
        double powershell = await TextStart("deploy.ps1");

        Assert.True(script > config, "a remote .sh shows the gutter's Run");
        Assert.Equal(config, powershell);
    });

    [Fact]
    public Task A_remote_tab_renamed_to_a_script_keeps_its_gutter_until_opened_again() => Headless.Run(async () =>
    {
        EditorTab tab = Remote("echo hi\n");
        (Avalonia.Controls.Window window, _) = await Show(tab);
        try
        {
            double before = tab.Editor.GutterPoint(0).X;

            tab.RenameRemote("nginx.sh", "sftp://user@host/etc/nginx/nginx.sh", "nginx.sh — user@host");

            Assert.Equal(before, tab.Editor.GutterPoint(0).X);
        }
        finally
        {
            window.Close();
        }
    });
}

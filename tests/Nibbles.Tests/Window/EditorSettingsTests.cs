using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using Nibbles.App;
using Nibbles.App.Preferences;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The editor's settings (R10): font, spacing of lines, ligatures, line numbers and Ctrl+wheel zoom are in force in
/// the editors open and in those opened after.</summary>
public sealed class EditorSettingsTests
{
    private static async Task<CodeEditor> Another(Rig rig)
    {
        File.WriteAllText(rig.PathOf("b.txt"), "other\n");
        rig.Window.OpenFile(rig.PathOf("b.txt"));
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
        return rig.Editor;
    }

    /// <summary>Puts the editor's settings back as the test ends, for they are kept between one test and the next.</summary>
    private sealed class Back(Settings settings) : IDisposable
    {
        public void Dispose()
        {
            settings.Reset(Declared.EditorFont);
            settings.Reset(Declared.FontSize);
            settings.Reset(Declared.LineSpacing);
            settings.Reset(Declared.Ligatures);
            settings.Reset(Declared.LineNumbers);
            settings.Reset(Declared.WheelZoom);
        }
    }

    private static async Task Settle() => await Headless.Pass(TimeSpan.FromMilliseconds(100));

    [Fact]
    public Task The_font_family_is_the_one_chosen_in_an_open_editor_and_a_new_one() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);

        settings.Change(Declared.EditorFont, "Cascadia Mono");
        await Settle();
        Assert.StartsWith("Cascadia Mono", rig.Editor.FontFamily.Name);
        CodeEditor next = await Another(rig);
        Assert.StartsWith("Cascadia Mono", next.FontFamily.Name);

        settings.Reset(Declared.EditorFont);
        await Settle();
        Assert.DoesNotContain("Cascadia Mono", next.FontFamily.Name);
    });

    [Fact]
    public Task Line_spacing_sets_the_height_of_a_line_in_an_open_editor_and_a_new_one() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\ny\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);

        double before = rig.Editor.LineSpacing;
        settings.Change(Declared.LineSpacing, 2.0);
        await Settle();
        Assert.Equal(2.0, rig.Editor.LineSpacing);
        Assert.NotEqual(before, rig.Editor.LineSpacing);
        Assert.Equal(2.0, (await Another(rig)).LineSpacing);
    });

    [Fact]
    public Task Ligatures_are_on_or_off_in_an_open_editor_and_a_new_one() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "a => b\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);
        Assert.False(rig.Editor.Ligatures);

        settings.Change(Declared.Ligatures, true);
        await Settle();
        Assert.True(rig.Editor.Ligatures);
        Assert.True((await Another(rig)).Ligatures);

        settings.Change(Declared.Ligatures, false);
        await Settle();
        Assert.False(rig.Editor.Ligatures);
    });

    [Fact]
    public Task Line_numbers_show_or_not_and_the_editor_is_laid_out_again() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\ny\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);
        CodeEditor editor = rig.Editor;
        double with = editor.GutterPoint(0).X;
        Assert.True(editor.ShowLineNumbers);

        settings.Change(Declared.LineNumbers, false);
        await Settle();
        Assert.False(editor.ShowLineNumbers);
        double without = editor.GutterPoint(0).X;
        Assert.True(without < with, $"{without} is not narrower than {with}");
        Assert.False((await Another(rig)).ShowLineNumbers);

        settings.Change(Declared.LineNumbers, true);
        await Settle();
        Assert.Equal(with, editor.GutterPoint(0).X);
    });

    [Fact]
    public Task Ctrl_wheel_changes_the_size_through_the_settings_when_on_and_does_nothing_when_off() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "x\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);
        Assert.True(settings.WheelZoom);
        double size = settings.EditorSize;

        rig.Window.MouseWheel(rig.MiddleOfText, new Vector(0, 1), RawInputModifiers.Control);
        await Settle();
        Assert.Equal(size + 1, settings.EditorSize);
        Assert.Equal(size + 1, rig.Editor.FontSize);
        Assert.Equal(size + 1, Settings.Load().EditorSize);

        CodeEditor next = await Another(rig);
        rig.Window.MouseWheel(rig.MiddleOfText, new Vector(0, -1), RawInputModifiers.Control);
        await Settle();
        Assert.Equal(size, next.FontSize);

        settings.Change(Declared.WheelZoom, false);
        await Settle();
        Assert.False(next.ZoomsWithWheel);
        rig.Window.MouseWheel(rig.MiddleOfText, new Vector(0, 1), RawInputModifiers.Control);
        await Settle();
        Assert.Equal(size, settings.EditorSize);
    });

    [Fact]
    public Task An_editor_with_a_chosen_font_spacing_and_no_line_numbers_is_drawn() => Headless.Run(async () =>
    {
        using Rig rig = await Rig.Open("a.txt", "public int Add(int a, int b)\n{\n    return a + b;   // a => b\n}\n");
        Settings settings = rig.Window.Held;
        using Back back = new(settings);
        settings.Change(Declared.EditorFont, "Cascadia Mono");
        settings.Change(Declared.LineSpacing, 1.8);
        settings.Change(Declared.LineNumbers, false);
        await Settle();
        rig.Shot("editor-font-spacing-no-numbers");
        Assert.False(rig.Editor.ShowLineNumbers);
    });
}

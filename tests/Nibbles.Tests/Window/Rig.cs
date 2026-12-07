using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Nibbles.App;
using Nibbles.App.Shell;
using Nibbles.Ui;

namespace Nibbles.Tests.Window;

/// <summary>One window on a folder made for it, and what a test does to it as a person would. What knows which editor
/// control the window uses is here alone (<see cref="Text"/>, <see cref="PointOf"/>), so that the tests stand while it is
/// replaced.</summary>
internal sealed class Rig : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-rig-").FullName;

    private Rig()
    {
        Themes.Load();
        Settings settings = Settings.Load();
        settings.ApplyTheme(Application.Current!);
        Window = new MainWindow(settings, folder) { Width = 1100, Height = 800 };
        Window.Show();
    }

    public MainWindow Window { get; }

    /// <summary>A window with a file of this text open in it, its editor drawn.</summary>
    public static async Task<Rig> Open(string name, string text)
    {
        Rig rig = new();
        File.WriteAllText(rig.PathOf(name), text);
        rig.Window.OpenFile(rig.PathOf(name));
        await Headless.Until(() => rig.Find<TextEditor>() is { Bounds.Height: > 0 }, "the editor to show");
        rig.Editor.TextArea.Focus();
        return rig;
    }

    public string PathOf(string name) => Path.Combine(folder, name);

    private TextEditor Editor => Find<TextEditor>()!;

    /// <summary>The open file's text as the editor holds it.</summary>
    public string Text => Editor.Text;

    /// <summary>The selected text.</summary>
    public string Selected => Editor.SelectedText;

    /// <summary>Puts the caret at an offset, as a click there would.</summary>
    public void CaretTo(int offset) => Editor.CaretOffset = offset;

    /// <summary>The text area's middle, in the window.</summary>
    public Point MiddleOfText => Of(Editor.TextArea.TextView).Center;

    /// <summary>Where the middle of the character at an offset is in the window.</summary>
    public Point PointOf(int offset)
    {
        TextView view = Editor.TextArea.TextView;
        Rect at = BackgroundGeometryBuilder.GetRectsForSegment(view, new TextSegment { StartOffset = offset, Length = 1 }).First();
        return view.TranslatePoint(at.Center, Window)!.Value;
    }

    /// <summary>The first shown control of a kind, if any.</summary>
    public T? Find<T>() where T : Control =>
        Window.GetVisualDescendants().OfType<T>().FirstOrDefault(control => control.IsEffectivelyVisible);

    public Rect Of(Control control) => new(control.TranslatePoint(default, Window)!.Value, control.Bounds.Size);

    public bool HasStickyLines => Find<Nibbles.Editor.StickyLines>() is { Bounds.Height: > 0 };

    public Rect? Card => Find<InfoCard>() is { } card ? Of(card) : null;

    public async Task PointAt(Point at)
    {
        Window.MouseMove(at);
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    public async Task Drag(Point from, Point to)
    {
        Window.MouseMove(from);
        Window.MouseDown(from, MouseButton.Left);
        for (int step = 1; step <= 10; step++)
        {
            Window.MouseMove(from + (to - from) * (step / 10.0), RawInputModifiers.LeftMouseButton);
        }
        Window.MouseUp(to, MouseButton.Left);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }

    public async Task Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        Window.KeyPressQwerty(key, modifiers);
        Window.KeyReleaseQwerty(key, modifiers);
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    public async Task Wheel(double lines)
    {
        Window.MouseWheel(MiddleOfText, new Vector(0, -lines));
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    public async Task Type(string words)
    {
        Window.KeyTextInput(words);
        await Headless.Pass(TimeSpan.FromMilliseconds(20));
    }

    /// <summary>The window as it is drawn, kept under artifacts/shots to be looked at.</summary>
    public void Shot(string name) => Shot(Window, name);

    public static void Shot(TopLevel window, string name)
    {
        string shots = Path.Combine(AppContext.BaseDirectory, "shots");
        Directory.CreateDirectory(shots);
        using Avalonia.Media.Imaging.Bitmap? frame = window.CaptureRenderedFrame();
        frame?.Save(Path.Combine(shots, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    public void Dispose()
    {
        Window.Close();
        try
        {
            Directory.Delete(folder, true);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // The folder's watcher may hold it a moment longer; it is a temporary folder.
        }
    }
}

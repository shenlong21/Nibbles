using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Nibbles.App.Shell;
using Nibbles.App.Windows;
using Nibbles.Core.State;
using Nibbles.Core.Trust;
using Nibbles.Editor;
using Nibbles.Ui;
using Passenger.Editor;

namespace Nibbles.Tests.Window;

/// <summary>One window on a folder made for it, and what a test does to it as a person would. What knows which editor
/// control the window uses is here alone (<see cref="Text"/>, <see cref="PointOf"/>), so that the tests stand while it is
/// replaced.</summary>
internal sealed class Rig : IDisposable
{
    private readonly string folder;
    private readonly string home = Directory.CreateTempSubdirectory("nibbles-home-").FullName;
    private readonly bool ownsFolder;
    private readonly string trustFolder = Directory.CreateTempSubdirectory("nibbles-trust-").FullName;
    private readonly List<TrustedFolders> trustLists = [];
    private readonly double width;
    private readonly double height;

    private Rig(bool trusted) : this(Directory.CreateTempSubdirectory("nibbles-rig-").FullName, true, 1100, 800, trusted)
    {
    }

    private Rig(string folder, bool ownsFolder, double width, double height, bool trusted)
    {
        this.folder = folder;
        this.ownsFolder = ownsFolder;
        this.width = width;
        this.height = height;
        if (trusted)
        {
            // As a person gives it, before the window opens.
            Trusted().Trust(folder);
        }
        // A session of the test's own: what other tests left in the folder of the run is not brought in.
        Window = Show(new Session());
    }

    /// <summary>A window of a given size on a folder that already exists, which the rig does not delete when it is done:
    /// whoever made the folder takes it away.</summary>
    /// <param name="folder">The folder.</param>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="trusted">False leaves the folder as one never answered for, for the tests of trust.</param>
    public static Rig On(string folder, double width, double height, bool trusted = true) => new(folder, false, width, height, trusted);

    /// <summary>The rig's own list of trusted folders, read from its file as a start reads it.</summary>
    private TrustedFolders Trusted()
    {
        TrustedFolders list = new(new KeptFile(Path.Combine(trustFolder, "trust.json")), () =>
        {
            HomeRead?.Invoke();
            return home;
        });
        trustLists.Add(list);
        return list;
    }

    /// <summary>Runs as the list of trusted folders asks where the home folder is, on the thread that asks: a test makes a slow
    /// disk of it.</summary>
    public Action? HomeRead { get; set; }

    /// <param name="session">The session, or null for the one in the file.</param>
    private MainWindow Show(Session? session)
    {
        // Never the person's own home folder, which a window with no folder stands on.
        Owner = new WindowsController(Application.Current!, session: session, trust: Trusted()) { Home = home };
        MainWindow window = Owner.Make(folder);
        window.Width = width;
        window.Height = height;
        window.Show();
        return window;
    }

    public MainWindow Window { get; private set; }

    /// <summary>The home folder of this rig's owner, which a window with no folder of its own stands on.</summary>
    public string Home => home;

    /// <summary>A second window of the same owner, on a folder (or with none of its own), as the owner makes one, shown.</summary>
    public MainWindow Another(string? on = null)
    {
        MainWindow window = Owner.Make(on);
        window.Restore();
        window.Width = width;
        window.Height = height;
        window.Show();
        return window;
    }

    /// <summary>The window's owner, one for each start.</summary>
    public WindowsController Owner { get; private set; } = null!;

    /// <summary>Closes the window and opens another on the same folder, as quitting and starting again does.</summary>
    public async Task Reopen(bool keepSession = false)
    {
        DateTime kept = File.GetLastWriteTimeUtc(WindowsController.SessionFile);
        Window.Close();
        // A save the disk refuses is let go by the window, as another program (a scanner) may hold the file. Only then is what it
        // kept saved again here: a window that did not save at all must fail its test. What refuses is said, so it is not taken
        // for a layout or a tab that was lost.
        string? refused = Owner.SaveRefused;
        await Headless.UntilOrSay(() =>
        {
            if (!keepSession || File.GetLastWriteTimeUtc(WindowsController.SessionFile) != kept)
            {
                return true;
            }
            if (refused is null)
            {
                return false;
            }
            try
            {
                Owner.Session.Save(WindowsController.SessionFile);
            }
            catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
            {
                refused = failed.Message;
            }
            return false;
        }, () => $"the window's session to be saved as it closed ({refused ?? "nothing refused it"})");
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
        // What the window kept as it closed, as a start brings it back; else a start with nothing kept.
        Window = Show(keepSession ? null : new Session());
        Window.Restore();
        await Headless.Pass(TimeSpan.FromMilliseconds(200));
    }

    /// <summary>A window with a file of this text open in it, its editor drawn.</summary>
    public static async Task<Rig> Open(string name, string text, bool trusted = true)
    {
        Rig rig = new(trusted);
        File.WriteAllText(rig.PathOf(name), text);
        rig.Window.OpenFile(rig.PathOf(name));
        await Headless.Until(() => rig.Find<CodeEditor>() is { Bounds.Height: > 0 }, "the editor to show");
        rig.Editor.Focus();
        return rig;
    }

    /// <summary>A window with nothing open in it.</summary>
    public static Rig Empty(bool trusted = true) => new(trusted);

    public string PathOf(string name) => Path.Combine(folder, name);

    public CodeEditor Editor => Find<CodeEditor>()!;

    /// <summary>The open file's text as the editor holds it.</summary>
    public string Text => Editor.Text;

    /// <summary>The selected text.</summary>
    public string Selected => Editor.SelectedText;

    /// <summary>Puts the caret at an offset, as a click there would.</summary>
    public void CaretTo(int offset) => Editor.CaretOffset = offset;

    /// <summary>The text area's middle, in the window.</summary>
    public Point MiddleOfText => Of(Editor).Center;

    /// <summary>Where the middle of the character at an offset is in the window.</summary>
    public Point PointOf(int offset)
    {
        Point from = Editor.PointOf(offset);
        Point to = Editor.PointOf(offset + 1);
        return Editor.TranslatePoint(new Point((from.X + to.X) / 2, from.Y + (Editor.LineHeight / 2)), Window)!.Value;
    }

    /// <summary>The open file's layer of cards and lists.</summary>
    public EditorLayer Layer => Find<EditorLayer>()!;

    /// <summary>Types what to replace by into the find bar's second field, and presses one of its buttons.</summary>
    public async Task Click(string button, string with)
    {
        TextBox field = Window.GetVisualDescendants().OfType<TextBox>().First(box => box.PlaceholderText == "Replace" && box.IsEffectivelyVisible);
        field.Text = with;
        Control found = Window.GetVisualDescendants().OfType<Button>().First(b => Equals(b.Content, button) && b.IsEffectivelyVisible);
        Shot("find-and-replace");
        Press(Window, Of(found).Center);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }

    /// <summary>Moves the mouse to a point and presses there, with no tip opening meanwhile. A slow machine takes longer over the
    /// move than a tip waits, and with no screen a tip lies in the window itself, where it takes the press; on a screen it is a
    /// window of its own.</summary>
    public static void Press(Avalonia.Controls.Window window, Point at, MouseButton button = MouseButton.Left, int times = 1)
    {
        ToolTip.SetServiceEnabled(window, false);
        try
        {
            window.MouseMove(at);
            for (int i = 0; i < times; i++)
            {
                window.MouseDown(at, button);
                window.MouseUp(at, button);
            }
        }
        finally
        {
            window.ClearValue(ToolTip.ServiceEnabledProperty);
        }
    }

    /// <summary>A left click in a control's middle.</summary>
    public async Task Click(Control control)
    {
        Press(Window, Of(control).Center);
        await Headless.Pass(TimeSpan.FromMilliseconds(50));
    }

    /// <summary>A double click in a control's middle, or at a point of it.</summary>
    public async Task DoubleClick(Control control, Point? at = null)
    {
        Press(Window, at ?? Of(control).Center, times: 2);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
    }

    /// <summary>A right click in a control's middle.</summary>
    public async Task RightClick(Control control)
    {
        Press(Window, Of(control).Center, MouseButton.Right);
        await Headless.Pass(TimeSpan.FromMilliseconds(100));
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

    /// <summary>The window as it is drawn, kept to be looked at in <c>shots</c> beside the tests, or where
    /// <c>NIBBLES_SHOTS</c> says: <c>scripts/test.ps1</c> gives each of its parts a folder of its own.</summary>
    public void Shot(string name) => Shot(Window, name);

    public static void Shot(TopLevel window, string name)
    {
        string shots = Environment.GetEnvironmentVariable("NIBBLES_SHOTS") is { Length: > 0 } said
            ? said
            : Path.Combine(AppContext.BaseDirectory, "shots");
        Directory.CreateDirectory(shots);
        using Avalonia.Media.Imaging.Bitmap? frame = window.CaptureRenderedFrame();
        frame?.Save(Path.Combine(shots, name + ".png"), new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    /// <summary>The window as it is drawn, written as a PNG to the path given (its folder made if need be) and not to
    /// <c>shots</c>. A window that draws nothing is a failure here, not a missing picture.</summary>
    /// <param name="path">The file written.</param>
    /// <param name="scale">How many pixels a unit is drawn with: 2 for a picture that stays sharp on a dense screen.</param>
    public void ShotTo(string path, double scale = 1)
    {
        if (Window.RenderScaling != scale)
        {
            Window.SetRenderScaling(scale);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using Avalonia.Media.Imaging.Bitmap frame = Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("The window drew nothing to take a picture of.");
        frame.Save(path, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
    }

    public void Dispose()
    {
        // Those made after the rig's own go first.
        foreach (MainWindow other in Owner.Windows.OfType<MainWindow>().Where(other => other != Window).ToList())
        {
            other.Close();
        }
        Window.Close();
        // The switch would keep each list, and this rig's windows with it, to the end of the run.
        trustLists.ForEach(list => list.LetGo());
        Delete(trustFolder);
        Delete(home);
        if (ownsFolder)
        {
            Delete(folder);
        }
    }

    private static void Delete(string path)
    {
        try
        {
            Directory.Delete(path, true);
        }
        catch (Exception failed) when (failed is IOException or UnauthorizedAccessException)
        {
            // The folder's watcher may hold it a moment longer; it is a temporary folder.
        }
    }
}

using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using AvaloniaEdit;
using Passenger.Editor;
using Passenger.Text;

// EditorTrial <passenger|avalonia> <file> [--wrap] [--shot out.png]
return AppBuilder.Configure<TrialApp>().UsePlatformDetect().WithInterFont().StartWithClassicDesktopLifetime(args);

internal sealed partial class TrialApp : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        var desktop = (IClassicDesktopStyleApplicationLifetime)ApplicationLifetime!;
        FallbackFonts.Install((_, _, _, _) => null, _ => { });
        string[] args = desktop.Args!;
        desktop.MainWindow = new TrialWindow(args[0], args[1], args.Contains("--wrap"),
            Array.IndexOf(args, "--shot") is var i and >= 0 ? args[i + 1] : null);
    }
}

internal sealed class TrialWindow : Window
{
    public TrialWindow(string kind, string path, bool wrap, string? shot)
    {
        Width = 1100;
        Height = 700;
        Title = $"Editor trial: {kind}";
        var font = new FontFamily("Cascadia Mono, Consolas");
        CodeFonts.Use(Application.Current!, font);
        Opened += async (_, _) =>
        {
            try
            {
                await Run(kind, path, wrap, shot, font);
            }
            catch (Exception failed)
            {
                File.WriteAllText(path + ".trial-error.txt", failed.ToString());
            }
            Close();
        };
    }

    private async Task Run(string kind, string path, bool wrap, string? shot, FontFamily font)
    {
        string text = File.ReadAllText(path);
        var watch = Stopwatch.StartNew();
        InputElement target;
        Action<int> caretTo;
        Action toEnd;
        Func<int> length;
        if (kind == "passenger")
        {
            var editor = new CodeEditor { FontSize = 13, SoftWrap = wrap, Document = new TextDocument(text) };
            Content = editor;
            target = editor;
            caretTo = offset => editor.GoTo(editor.Document.Snapshot.GetPosition(offset));
            toEnd = () => editor.ScrollToEnd();
            length = () => editor.Document.Snapshot.Length;
        }
        else
        {
            var editor = new TextEditor { FontSize = 13, FontFamily = font, WordWrap = wrap, ShowLineNumbers = true };
            editor.Options.InheritWordWrapIndentation = true;
            editor.Text = text;
            Content = editor;
            target = editor.TextArea;
            caretTo = offset =>
            {
                editor.CaretOffset = offset;
                editor.TextArea.Caret.BringCaretToView();
            };
            toEnd = () => editor.ScrollToEnd();
            length = () => editor.Document.TextLength;
        }
        await Frames(2);
        double shown = watch.Elapsed.TotalMilliseconds;
        target.Focus();
        await Task.Delay(500);
        if (shot is not null)
        {
            var bitmap = new RenderTargetBitmap(new PixelSize((int)Bounds.Width, (int)Bounds.Height));
            bitmap.Render(this);
            bitmap.Save(shot);
        }

        watch.Restart();
        toEnd();
        await Frames(2);
        double end = watch.Elapsed.TotalMilliseconds;

        caretTo(length() / 2);
        await Frames(2);
        int before = length();
        watch.Restart();
        for (int i = 0; i < 30; i++)
        {
            target.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = "x" });
            await Frames(1);
        }
        double key = watch.Elapsed.TotalMilliseconds / 30;
        int typed = length() - before;

        await Task.Delay(1500);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        using Process self = Process.GetCurrentProcess();
        Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "{0,-9} {1,-14} wrap={2,-5} shown={3,7:F0}ms toEnd={4,7:F0}ms key={5,7:F1}ms typed={6} private={7,5:F0}MB working={8,5:F0}MB",
            kind, System.IO.Path.GetFileName(path), wrap, shown, end, key, typed,
            self.PrivateMemorySize64 / 1048576.0, self.WorkingSet64 / 1048576.0));
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var frame = new TaskCompletionSource();
            RequestAnimationFrame(_ => Dispatcher.UIThread.Post(frame.SetResult, DispatcherPriority.Background));
            await frame.Task;
        }
    }
}

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Nibbles.Terminal.Support;

namespace Nibbles.Prototype;

internal sealed class App : Application
{
    // The 16 ANSI colours, in order.
    private static readonly string[] Ansi =
    [
        "#3B4048", "#E06C75", "#7FC97F", "#E5C07B", "#61AFEF", "#C678DD", "#56B6C2", "#C8CCD4",
        "#6B7280", "#FF7B85", "#98E098", "#F5D08B", "#7FC1FF", "#D898ED", "#76D6E2", "#FFFFFF",
    ];

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        Styles.Add(new FluentTheme());
        Styles.Add(new StyleInclude(new Uri("avares://Nibbles.Prototype/"))
        {
            Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml"),
        });

        for (int i = 0; i < Ansi.Length; i++)
        {
            Add($"Terminal.Ansi{i}", Ansi[i]);
        }
        Add(TokenKeys.Terminal_Background, "#0F141C");
        Add(TokenKeys.Terminal_Foreground, "#D5DAE3");
        Add(TokenKeys.Terminal_Cursor, "#D5DAE3");
        Add(TokenKeys.Terminal_Selection, "#2D4F7C");
        Add(TokenKeys.Syntax_Link, "#61AFEF");
        Add(TokenKeys.Editor_LinkUnderline, "#61AFEF");
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string folder = desktop.Args is [var first, ..] ? Path.GetFullPath(first) : Environment.CurrentDirectory;
            desktop.MainWindow = new PrototypeWindow(folder);
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void Add(string key, string colour) => Resources[key] = new SolidColorBrush(Color.Parse(colour));
}

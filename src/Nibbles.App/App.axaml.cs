using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Nibbles.App.Shell;
using Nibbles.Core.State;

namespace Nibbles.App;

internal sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Themes.Load();
            Settings settings = Settings.Load();
            settings.ApplyTheme(this);
            // The system turning high contrast on or off: only that changes which theme is shown.
            bool asked = Themes.SystemAsksContrast(this);
            PlatformSettings?.ColorValuesChanged += (_, _) =>
            {
                if (asked != Themes.SystemAsksContrast(this))
                {
                    asked = !asked;
                    settings.ApplyTheme(this);
                }
            };

            // "nibbles <folder>" opens the folder; "nibbles <file>" opens its folder and the file; "nibbles" alone
            // opens the folder last left.
            Session session = Session.Load(MainWindow.SessionFile);
            string? given = desktop.Args is [var first, ..] ? Path.GetFullPath(first) : null;
            bool isFile = given is not null && File.Exists(given);
            string folder = isFile ? Path.GetDirectoryName(given)!
                : given ?? (Directory.Exists(session.LastFolder) ? session.LastFolder! : Environment.CurrentDirectory);
            if (!Directory.Exists(folder))
            {
                folder = Environment.CurrentDirectory;
            }
            MainWindow window = new(settings, folder);
            window.Restore(session);
            if (isFile)
            {
                window.OpenFile(given!);
            }
            window.StartUpdates();
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}

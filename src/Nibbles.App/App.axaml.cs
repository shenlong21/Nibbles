using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Nibbles.App;

internal sealed class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            Settings settings = Settings.Load();
            settings.ApplyTheme(this);

            // "nibbles <folder>" opens the folder; "nibbles <file>" opens its folder and the file.
            string target = Path.GetFullPath(desktop.Args is [var first, ..] ? first : ".");
            bool isFile = File.Exists(target);
            MainWindow window = new(settings, isFile ? Path.GetDirectoryName(target)! : target);
            if (isFile)
            {
                window.OpenFile(target);
            }
            desktop.MainWindow = window;
        }
        base.OnFrameworkInitializationCompleted();
    }
}

using Avalonia;
using Nibbles.Prototype;

AppBuilder.Configure<App>()
    .UsePlatformDetect()
    .WithInterFont()
    .StartWithClassicDesktopLifetime(args);

// Small stand-ins for what the ported terminal took from Passenger's editor and core projects.
// Adapted from Passenger (https://github.com/Zaneris/passenger), MIT, Copyright (c) 2026 Ted L.
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace Nibbles.Terminal.Support;

/// <summary>How a caret blinks: shown for <see cref="Shown"/>, then hidden for <see cref="Hidden"/>.</summary>
public sealed record CaretBlink(TimeSpan Shown, TimeSpan Hidden)
{
    public static readonly CaretBlink Default = new(TimeSpan.FromMilliseconds(530), TimeSpan.FromMilliseconds(530));

    public bool Blinks => Shown > TimeSpan.Zero && Hidden > TimeSpan.Zero;

    public TimeSpan While(bool shown) => shown ? Shown : Hidden;
}

/// <summary>The theme resources the terminal draws with. The app gives each a brush.</summary>
public static class TokenKeys
{
    public const string Terminal_Ansi0 = "Terminal.Ansi0";
    public const string Terminal_Ansi1 = "Terminal.Ansi1";
    public const string Terminal_Ansi2 = "Terminal.Ansi2";
    public const string Terminal_Ansi3 = "Terminal.Ansi3";
    public const string Terminal_Ansi4 = "Terminal.Ansi4";
    public const string Terminal_Ansi5 = "Terminal.Ansi5";
    public const string Terminal_Ansi6 = "Terminal.Ansi6";
    public const string Terminal_Ansi7 = "Terminal.Ansi7";
    public const string Terminal_Ansi8 = "Terminal.Ansi8";
    public const string Terminal_Ansi9 = "Terminal.Ansi9";
    public const string Terminal_Ansi10 = "Terminal.Ansi10";
    public const string Terminal_Ansi11 = "Terminal.Ansi11";
    public const string Terminal_Ansi12 = "Terminal.Ansi12";
    public const string Terminal_Ansi13 = "Terminal.Ansi13";
    public const string Terminal_Ansi14 = "Terminal.Ansi14";
    public const string Terminal_Ansi15 = "Terminal.Ansi15";
    public const string Terminal_Background = "Terminal.Background";
    public const string Terminal_Foreground = "Terminal.Foreground";
    public const string Terminal_Cursor = "Terminal.Cursor";
    public const string Terminal_Selection = "Terminal.Selection";
    public const string Editor_SearchMatch = "EditorSearchMatchBrush";
    public const string Syntax_Link = "Syntax.Link";
    public const string Editor_LinkUnderline = "Editor.LinkUnderline";
}

internal static class Tokens
{
    public static IBrush? Find(IResourceHost host, string key) =>
        host.TryFindResource(key, (host as IThemeVariantHost)?.ActualThemeVariant, out object? found) ? found as IBrush : null;
}

internal static class Observed
{
    /// <summary>Writes a fault of work nothing awaits to the trace, so it is not lost silently.</summary>
    public static void Observe(Task work) =>
        _ = work.ContinueWith(faulted => System.Diagnostics.Trace.TraceError(faulted.Exception!.ToString()),
            CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
}

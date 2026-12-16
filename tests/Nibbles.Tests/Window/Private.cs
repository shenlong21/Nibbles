using Avalonia.Controls;
using Avalonia.VisualTree;
using Nibbles.Terminal;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>The check every picture passes before it is taken: nothing the window shows, in its title, its text or its
/// terminals, holds the person's name, the machine's name or the profile's path. A picture is published, so a name that got
/// into one (a shell prompt, a path, a profile that prints) is a fault found before it is kept.</summary>
internal static class Private
{
    /// <summary>What must not show: the user's name, the machine's and the user profile's folder.</summary>
    private static IReadOnlyList<string> Secrets() =>
    [
        .. new[]
        {
            Environment.UserName,
            Environment.MachineName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        }.Where(secret => secret.Length >= 3).Distinct(StringComparer.OrdinalIgnoreCase)
    ];

    /// <summary>Everything written in the window that is visible: its title, each text and text box, each terminal's screen, with
    /// where it is.</summary>
    public static IReadOnlyList<(string Place, string Text)> Shown(Rig rig)
    {
        List<(string, string)> shown = [("the window's title", rig.Window.Title ?? string.Empty)];
        foreach (Avalonia.Visual visual in rig.Window.GetVisualDescendants())
        {
            switch (visual)
            {
                case TextBlock { IsEffectivelyVisible: true, Text: { Length: > 0 } text }:
                    shown.Add(("a text", text));
                    break;
                case TextBox { IsEffectivelyVisible: true, Text: { Length: > 0 } text }:
                    shown.Add(("a text box", text));
                    break;
                case TerminalView { Session: not null } terminal:
                    shown.Add(("a terminal's screen", terminal.Session.Screen.ScreenText()));
                    break;
            }
        }
        return shown;
    }

    /// <summary>Fails, saying where, if anything shown holds a secret. It names the place and which of the secrets, never the
    /// secret or the text around it.</summary>
    public static void Check(Rig rig)
    {
        IReadOnlyList<string> secrets = Secrets();
        List<string> found = [];
        foreach ((string place, string text) in Shown(rig))
        {
            for (int each = 0; each < secrets.Count; each++)
            {
                if (text.Contains(secrets[each], StringComparison.OrdinalIgnoreCase))
                {
                    found.Add($"{place} holds private thing {each + 1} (the user's name, the machine's or the profile's folder)");
                }
            }
        }
        Assert.True(found.Count == 0, "A picture would show something private: " + string.Join("; ", found));
    }
}

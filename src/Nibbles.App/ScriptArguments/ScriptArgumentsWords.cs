namespace Nibbles.App.ScriptArguments;

/// <summary>Every word about a script's arguments, local or on a server: the command, its dialog and the notice.</summary>
internal static class ScriptArgumentsWords
{
    /// <summary>The command's name, on the path bar's button and in a server page's menu.</summary>
    public const string SetArguments = "Set Arguments…";

    public const string PaletteAction = "Set Script Arguments";

    public const string Why = "no script is in front";

    public const string Clear = "Clear";

    public static string DialogTitle(string name) => $"Arguments for {name}";

    public static string RunsWith(string arguments) => $"Runs with arguments: {arguments}";
}

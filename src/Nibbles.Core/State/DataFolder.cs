namespace Nibbles.Core.State;

/// <summary>Where Nibbles keeps what is the user's: settings, the session, connections, saved secrets and their own themes.
/// <c>NIBBLES_HOME</c> names another folder, which the tests of the window do so that they never touch the user's.</summary>
public static class DataFolder
{
    public const string Variable = "NIBBLES_HOME";

    public static string Root => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } named
        ? named
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Nibbles");

    public static string Of(string name) => Path.Combine(Root, name);
}

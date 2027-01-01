namespace Nibbles.Core.Features;

/// <summary>Every feature that can be turned off, each declared once. A new one is added here and to <see cref="All"/>, and
/// given its setting in the App's <c>Declared</c>; a rule test fails one that lacks either (docs/feature-switches.md).</summary>
public static class AppFeatures
{
    /// <summary>Everything that moves for the look of it. Each animation is a part of this one.</summary>
    public static readonly Feature Animations = new("Animations");

    /// <summary>The side panels slide open and shut.</summary>
    public static readonly Feature SidePanelAnimation = new("SidePanelAnimation", Animations);

    /// <summary>The rows under a folder, or under any row of a tree, slide open and shut.</summary>
    public static readonly Feature FolderAnimation = new("FolderAnimation", Animations);

    /// <summary>The lines under a fold in the editor slide as it folds and unfolds.</summary>
    public static readonly Feature CodeFoldAnimation = new("CodeFoldAnimation", Animations);

    /// <summary>A script, local or on a server, can be given arguments that its runs pass to it.</summary>
    public static readonly Feature ScriptArguments = new("ScriptArguments");

    /// <summary>The picture some themes draw behind the window's areas.</summary>
    public static readonly Feature BackgroundPicture = new("BackgroundPicture");

    /// <summary>A folder is trusted before Git or a language server runs in it; off, every folder is.</summary>
    public static readonly Feature FolderTrust = new("FolderTrust");

    public static IReadOnlyList<Feature> All { get; } =
        [Animations, SidePanelAnimation, FolderAnimation, CodeFoldAnimation, ScriptArguments, BackgroundPicture, FolderTrust];
}

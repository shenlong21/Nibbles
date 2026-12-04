using Avalonia.Controls;

namespace Nibbles.App.Connections;

/// <summary>What the connections ask of the window around them.</summary>
internal interface IConnectionsHost
{
    /// <summary>The open folder, whose servers are shown.</summary>
    string Folder { get; }

    /// <summary>The window a dialog belongs to.</summary>
    Window Owner { get; }

    /// <summary>Whether the user agreed to keep passwords unencrypted where no keyring runs (asked once, remembered).</summary>
    bool PlainSecretsAllowed { get; set; }

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}

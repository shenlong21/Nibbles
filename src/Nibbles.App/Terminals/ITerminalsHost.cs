namespace Nibbles.App.Terminals;

/// <summary>What the terminals ask of the window around them.</summary>
internal interface ITerminalsHost
{
    /// <summary>The editor's text size, which a terminal takes too.</summary>
    double FontSize { get; }

    /// <summary>Every open tab, terminals moved into the tab bar among them.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    /// <summary>Gives the keys back to the editor in front.</summary>
    void FocusEditor();

    /// <summary>Does something that may fail on the disk, saying why in the status bar if it does.</summary>
    void Try(Action work);
}

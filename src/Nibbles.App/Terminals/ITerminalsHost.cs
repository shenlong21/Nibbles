namespace Nibbles.App.Terminals;

/// <summary>What the terminals ask of the window around them.</summary>
internal interface ITerminalsHost
{
    /// <summary>What a terminal takes from the settings: its size (its own, else the editor's), cursor and copy on selection.</summary>
    TerminalLook Look { get; }

    /// <summary>Where a terminal stands in a window with no folder: the user's own folder.</summary>
    string Standing { get; }

    /// <summary>The kept shell (an id of <see cref="Nibbles.Core.Scripts.TerminalShells"/>), which a new terminal starts.</summary>
    string Shell { get; }

    /// <summary>Every open tab, terminals moved into the tab bar among them.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    /// <summary>Whether the terminal panel shows. The panel's own IsVisible does not say: it stays true while its area is away.</summary>
    bool PanelShown { get; }

    /// <summary>Shows the terminal panel in the panel under the editor, as it stands (a terminal to be put in it).</summary>
    void ShowPanel();

    /// <summary>Shows the terminal panel at a terminal, or puts it away, as its stripe button does.</summary>
    void TogglePanel();

    /// <summary>Brings a tab of the editor's tab bar forward (a terminal moved there).</summary>
    void Activate(ITab tab);

    /// <summary>Gives the keys back to the editor in front.</summary>
    void FocusEditor();

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);

    /// <summary>Does something that may fail on the disk, saying why in the status bar if it does.</summary>
    void Try(Action work);
}

using Nibbles.Editor;

namespace Nibbles.App.History;

/// <summary>What Local History asks of the window around it.</summary>
internal interface IHistoryHost
{
    /// <summary>The editor in front, if any.</summary>
    EditorTab? Current { get; }

    /// <summary>The size a comparison's text takes.</summary>
    double FontSize { get; }

    /// <summary>The open tabs.</summary>
    IEnumerable<ITab> OpenTabs { get; }

    /// <summary>Puts a tab in front, adding it first if it is not open.</summary>
    void Show(ITab tab);

    /// <summary>Opens a file and answers its editor, or null where it cannot be opened.</summary>
    EditorTab? Open(string path);

    /// <summary>Says something in the status bar.</summary>
    void Say(string text);
}

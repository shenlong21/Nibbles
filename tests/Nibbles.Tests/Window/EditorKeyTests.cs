using System.Reflection;
using Nibbles.App;
using Nibbles.Editor;
using Passenger.Editor;
using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A key the window names is the window's: the editor, which hears a key first, must not hold it.</summary>
public sealed class EditorKeyTests
{
    /// <summary>What the menu names and the editor itself does.</summary>
    private static readonly string[] TheEditors =
    [
        nameof(Shortcuts.Undo), nameof(Shortcuts.Redo), nameof(Shortcuts.Cut), nameof(Shortcuts.Copy), nameof(Shortcuts.Paste),
        nameof(Shortcuts.SelectAll), nameof(Shortcuts.Delete),
        nameof(Shortcuts.MoveLineUp), nameof(Shortcuts.MoveLineDown), nameof(Shortcuts.DuplicateLine), nameof(Shortcuts.DeleteLine),
        nameof(Shortcuts.JoinLines), nameof(Shortcuts.LineComment), nameof(Shortcuts.BlockComment), nameof(Shortcuts.NextOccurrence),
        nameof(Shortcuts.AllOccurrences), nameof(Shortcuts.CaretAbove), nameof(Shortcuts.CaretBelow), nameof(Shortcuts.ColumnMode),
        nameof(Shortcuts.MatchBracket), nameof(Shortcuts.PasteAsPlainText), nameof(Shortcuts.NewLineBelow), nameof(Shortcuts.NewLineAbove),
    ];

    /// <summary>Keys heard only where no editor has them: in a popup of the window's.</summary>
    private static readonly string[] InPopups = [nameof(Shortcuts.KeepFound)];

    /// <summary>Keys heard only by a server's page, which has no editor: Alt+Up is the editor's line move, and the page's up.</summary>
    private static readonly string[] OnPages = [nameof(Shortcuts.FolderUp), nameof(Shortcuts.TypePath)];

    [Fact]
    public Task TheEditorHoldsNoKeyOfTheWindow() => Headless.Run(() =>
    {
        Keymap editor = CodeEditors.Create(13).Keymap!;
        List<string> taken = [];
        foreach (FieldInfo field in typeof(Shortcuts).GetFields().Where(field => !TheEditors.Contains(field.Name) && !InPopups.Contains(field.Name) && !OnPages.Contains(field.Name)))
        {
            string keys = (string)field.GetRawConstantValue()!;
            foreach ((string action, _) in editor.Conflicts(string.Empty, Shortcut.Parse(AsTheEditorWrites(keys))))
            {
                taken.Add($"{field.Name} ({keys}) is the editor's {action}");
            }
        }
        Assert.True(taken.Count == 0, string.Join(Environment.NewLine, taken));
        return Task.CompletedTask;
    });

    /// <summary>Keys as a keymap writes them: the gestures of a two-key command are told apart by a comma.</summary>
    private static string AsTheEditorWrites(string keys) => string.Join(" , ", keys.Split(' ').Select(AsOneGesture));

    private static string AsOneGesture(string gesture) => string.Join(' ', gesture.Split('+').Select(part => part switch
    {
        "Ctrl" => "control",
        "Shift" => "shift",
        "Alt" => "alt",
        "," => "COMMA",
        "`" => "BACK_QUOTE",
        "=" => "EQUALS",
        "-" => "MINUS",
        "PageUp" => "PAGE_UP",
        "Tab" => "TAB",
        "PageDown" => "PAGE_DOWN",
        _ => part.ToUpperInvariant(),
    }));
}

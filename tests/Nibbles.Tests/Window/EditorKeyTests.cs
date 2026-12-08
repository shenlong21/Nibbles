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
    ];

    [Fact]
    public Task TheEditorHoldsNoKeyOfTheWindow() => Headless.Run(() =>
    {
        Keymap editor = CodeEditors.Create(13).Keymap!;
        List<string> taken = [];
        foreach (FieldInfo field in typeof(Shortcuts).GetFields().Where(field => !TheEditors.Contains(field.Name)))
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

    private static string AsTheEditorWrites(string keys) => string.Join(' ', keys.Split('+').Select(part => part switch
    {
        "Ctrl" => "control",
        "Shift" => "shift",
        "Alt" => "alt",
        "," => "COMMA",
        "`" => "BACK_QUOTE",
        "PageUp" => "PAGE_UP",
        "PageDown" => "PAGE_DOWN",
        _ => part.ToUpperInvariant(),
    }));
}

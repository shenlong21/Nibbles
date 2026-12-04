using System.Reflection;
using Avalonia.Input;
using Nibbles.Ui;
using Xunit;

namespace Nibbles.Tests;

public sealed class KeyWordsTests
{
    [Theory]
    [InlineData("Ctrl+S", Key.S, KeyModifiers.Control)]
    [InlineData("Ctrl+,", Key.OemComma, KeyModifiers.Control)]
    [InlineData("Ctrl+Shift+`", Key.OemTilde, KeyModifiers.Control | KeyModifiers.Shift)]
    [InlineData("Shift+Alt+F", Key.F, KeyModifiers.Shift | KeyModifiers.Alt)]
    [InlineData("Ctrl+PageDown", Key.PageDown, KeyModifiers.Control)]
    [InlineData("F12", Key.F12, KeyModifiers.None)]
    public void The_shortcuts_words_name_their_keys(string keys, Key key, KeyModifiers modifiers)
    {
        KeyGesture gesture = KeyWords.Gesture(keys);

        Assert.Equal((key, modifiers), (gesture.Key, gesture.KeyModifiers));
    }

    [Fact]
    public void Every_shortcut_the_window_names_is_keys()
    {
        Type shortcuts = Assembly.Load("nibbles").GetType("Nibbles.App.Shortcuts")!;
        foreach (FieldInfo field in shortcuts.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            string keys = (string)field.GetRawConstantValue()!;
            Assert.NotEqual(Key.None, KeyWords.Gesture(keys).Key);
        }
    }
}

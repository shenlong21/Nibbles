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
    [InlineData("Ctrl+6", Key.D6, KeyModifiers.Control)]
    [InlineData("Ctrl+7", Key.D7, KeyModifiers.Control)]
    [InlineData("Ctrl+8", Key.D8, KeyModifiers.Control)]
    [InlineData("Ctrl+Shift+9", Key.D9, KeyModifiers.Control | KeyModifiers.Shift)]
    public void The_shortcuts_words_name_their_keys(string keys, Key key, KeyModifiers modifiers)
    {
        KeyGesture gesture = KeyWords.Gesture(keys);

        Assert.Equal((key, modifiers), (gesture.Key, gesture.KeyModifiers));
    }

    [Theory]
    [InlineData("Ctrl+K Ctrl+Q", Key.K, Key.Q)]
    [InlineData("Ctrl+K Ctrl+1", Key.K, Key.D1)]
    [InlineData("Ctrl+K Ctrl+5", Key.K, Key.D5)]
    [InlineData("Ctrl+K Ctrl+O", Key.K, Key.O)]
    public void A_chord_is_two_gestures_pressed_one_after_the_other(string keys, Key first, Key second)
    {
        KeyChord chord = KeyWords.Chord(keys);

        Assert.True(chord.IsTwoKeys);
        Assert.Equal((first, KeyModifiers.Control), (chord.First.Key, chord.First.KeyModifiers));
        Assert.Equal((second, KeyModifiers.Control), (chord.Second!.Key, chord.Second.KeyModifiers));
    }

    [Fact]
    public void A_single_gesture_is_a_chord_of_one_and_three_are_refused()
    {
        KeyChord one = KeyWords.Chord("Ctrl+Shift+Enter");

        Assert.False(one.IsTwoKeys);
        Assert.Equal((Key.Enter, KeyModifiers.Control | KeyModifiers.Shift), (one.First.Key, one.First.KeyModifiers));
        Assert.Throws<FormatException>(() => KeyWords.Chord("Ctrl+K Ctrl+K Ctrl+K"));
    }

    [Fact]
    public void Every_shortcut_the_window_names_is_keys()
    {
        Type shortcuts = Assembly.Load("nibbles").GetType("Nibbles.App.Shortcuts")!;
        foreach (FieldInfo field in shortcuts.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            string keys = (string)field.GetRawConstantValue()!;
            // A command of two keys is two gestures.
            KeyChord chord = KeyWords.Chord(keys);
            Assert.NotEqual(Key.None, chord.First.Key);
            Assert.NotEqual(Key.None, chord.Second?.Key ?? chord.First.Key);
        }
    }
}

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

    /// <summary>The marks of punctuation a shortcut may name, and the key each is.</summary>
    private static readonly Dictionary<string, Key> Marks = new()
    {
        [","] = Key.OemComma, ["."] = Key.OemPeriod, ["`"] = Key.OemTilde, ["="] = Key.OemPlus, ["-"] = Key.OemMinus,
        ["/"] = Key.OemQuestion, ["\\"] = Key.OemPipe,
    };

    [Fact]
    public void Every_gesture_of_every_shortcut_parses_to_the_key_its_words_name()
    {
        // A lone digit or mark that the parser does not know is read as a number of Avalonia's Key (Ctrl+6 was Ctrl+Enter).
        Type shortcuts = Assembly.Load("nibbles").GetType("Nibbles.App.Shortcuts")!;
        List<string> faults = [];
        foreach (FieldInfo field in shortcuts.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            string keys = (string)field.GetRawConstantValue()!;
            foreach (string gesture in keys.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string word = gesture[(gesture.LastIndexOf('+', gesture.Length - 2) + 1)..];
                Key expected = Marks.TryGetValue(word, out Key mark) ? mark
                    : word.Length == 1 && char.IsAsciiDigit(word[0]) ? Enum.Parse<Key>($"D{word}")
                    : word.Length == 1 && char.IsAsciiLetter(word[0]) ? Enum.Parse<Key>(word.ToUpperInvariant())
                    : word.Length > 1 && Enum.TryParse(word, out Key named) ? named
                    : Key.None;
                Key parsed = KeyWords.Gesture(gesture).Key;
                if (expected == Key.None || parsed != expected)
                {
                    faults.Add($"{field.Name} ({keys}): \"{word}\" is read as {parsed}, not {expected}");
                }
            }
        }
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    }
}

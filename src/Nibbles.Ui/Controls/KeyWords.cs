using Avalonia.Input;

namespace Nibbles.Ui;

/// <summary>Keys as the App's shortcuts write them ("Ctrl+Shift+F", "Ctrl+,", "Ctrl+`") and as a press is matched against
/// them: the words a menu, a tip and the palette show, and the gesture the window hears, from one string.</summary>
public static class KeyWords
{
    /// <summary>The gesture <paramref name="keys"/> names: its last part a key's name, or a mark of punctuation.</summary>
    public static KeyGesture Gesture(string keys)
    {
        int last = keys.LastIndexOf('+', keys.Length - 2);
        string key = keys[(last + 1)..] switch
        {
            "," => nameof(Key.OemComma),
            "." => nameof(Key.OemPeriod),
            "`" => nameof(Key.OemTilde),
            "=" => nameof(Key.OemPlus),
            "-" => nameof(Key.OemMinus),
            "0" => nameof(Key.D0),
            "/" => nameof(Key.OemQuestion),
            "\\" => nameof(Key.OemPipe),
            var named => named,
        };
        return KeyGesture.Parse(last < 0 ? key : $"{keys[..(last + 1)]}{key}");
    }
}

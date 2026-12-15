using Avalonia.Input;

namespace Nibbles.Ui;

/// <summary>Keys as the App's shortcuts write them ("Ctrl+Shift+F", "Ctrl+,", "Ctrl+`") and as a press is matched against
/// them: the words a menu, a tip and the palette show, and the gesture the window hears, from one string.</summary>
public static class KeyWords
{
    /// <summary>The keys <paramref name="keys"/> names: one gesture ("Ctrl+S"), or two pressed one after the other, written
    /// with a space between ("Ctrl+K Ctrl+Q").</summary>
    public static KeyChord Chord(string keys)
    {
        string[] parts = keys.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            1 => new KeyChord(Gesture(parts[0]), null),
            2 => new KeyChord(Gesture(parts[0]), Gesture(parts[1])),
            _ => throw new FormatException($"Keys are one gesture or two, not '{keys}'"),
        };
    }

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
            "1" => nameof(Key.D1),
            "2" => nameof(Key.D2),
            "3" => nameof(Key.D3),
            "4" => nameof(Key.D4),
            "5" => nameof(Key.D5),
            "6" => nameof(Key.D6),
            "7" => nameof(Key.D7),
            "8" => nameof(Key.D8),
            "9" => nameof(Key.D9),
            "/" => nameof(Key.OemQuestion),
            "\\" => nameof(Key.OemPipe),
            var named => named,
        };
        return KeyGesture.Parse(last < 0 ? key : $"{keys[..(last + 1)]}{key}");
    }
}

/// <summary>One or two gestures that make a shortcut: <see cref="Second"/> is null for a single press.</summary>
/// <param name="First">The first press.</param>
/// <param name="Second">The press that must follow it, or null.</param>
public sealed record KeyChord(KeyGesture First, KeyGesture? Second)
{
    /// <summary>Whether a second press is waited for.</summary>
    public bool IsTwoKeys => Second is not null;
}

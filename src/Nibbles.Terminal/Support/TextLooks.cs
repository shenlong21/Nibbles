// Adapted from Passenger (https://github.com/Zaneris/passenger), MIT, Copyright (c) 2026 Ted L.
// See THIRD_PARTY_NOTICES.md.
namespace Nibbles.Terminal.Support;

/// <summary>How a look colours its text or ground: a theme token's colour, a colour of its own, or neither (the text's own
/// colour, no ground).</summary>
public readonly record struct LookColour
{
    /// <summary>The theme token whose colour it is, or null.</summary>
    public string? Token { get; private init; }

    /// <summary>A colour of its own as 0xAARRGGBB, where it names no token; 0 for neither.</summary>
    public uint Argb { get; private init; }

    public bool IsNone => Token is null && Argb == 0;

    public static LookColour Of(string token) => new() { Token = token };

    /// <summary>A colour of its own, from its red, green and blue (0xRRGGBB).</summary>
    public static LookColour Of(int rgb) => new() { Argb = 0xFF000000 | (uint)(rgb & 0xFFFFFF) };
}

/// <summary>How a look sets its text beside its colours.</summary>
[Flags]
public enum LookStyle : byte
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Underline = 4,
    Strike = 8,
}

/// <summary>A look a highlighter gives a stretch beyond the theme's kinds (a program's own colours in a console): its text's
/// colour, drawn at <paramref name="Opacity"/>, its ground and how its text is set.</summary>
public readonly record struct TextLook(LookColour Fore, LookColour Back, LookStyle Style, double Opacity = 1);

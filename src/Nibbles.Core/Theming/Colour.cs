using System.Globalization;

namespace Nibbles.Core.Theming;

/// <summary>A colour, with the arithmetic a palette needs: lightness moved while hue and chroma hold (OKLab), colours mixed,
/// and WCAG's contrast ratio. The method follows the theme generator of Passenger (MIT), which this ports.</summary>
public readonly record struct Colour(byte A, byte R, byte G, byte B)
{
    public static Colour Rgb(byte r, byte g, byte b) => new(255, r, g, b);

    /// <summary>"#RRGGBB" or "#AARRGGBB".</summary>
    public static Colour Parse(string text)
    {
        if (!TryParse(text, out Colour colour))
        {
            throw new FormatException($"\"{text}\" is not a colour (#RRGGBB or #AARRGGBB).");
        }
        return colour;
    }

    public static bool TryParse(string? text, out Colour colour)
    {
        colour = default;
        if (text is not { Length: 7 or 9 } || text[0] != '#')
        {
            return false;
        }
        string digits = text[1..];
        if (!uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint value))
        {
            return false;
        }
        colour = digits.Length == 6
            ? new Colour(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value)
            : new Colour((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    /// <summary>"#RRGGBB" for an opaque colour, "#AARRGGBB" otherwise.</summary>
    public override string ToString() => A == 255 ? $"#{R:X2}{G:X2}{B:X2}" : $"#{A:X2}{R:X2}{G:X2}{B:X2}";

    /// <summary>The colour at an opacity from 0 to 1 of its own.</summary>
    public Colour WithAlpha(double opacity) => this with { A = (byte)Math.Round(Math.Clamp(opacity, 0, 1) * 255) };

    // ---- colour spaces ----

    private static double Linear(double v) => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);

    private static double Gamma(double v) => v <= 0.0031308 ? 12.92 * v : 1.055 * Math.Pow(Math.Max(v, 0), 1 / 2.4) - 0.055;

    private (double L, double A, double B) Lab()
    {
        double r = Linear(R / 255.0), g = Linear(G / 255.0), b = Linear(B / 255.0);
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static (double R, double G, double B) FromLab(double lightness, double a, double b)
    {
        double l = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        double m = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        double s = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        return (Gamma(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
                Gamma(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
                Gamma(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s));
    }

    private static bool InGamut((double R, double G, double B) c) =>
        c.R is >= -0.0005 and <= 1.0005 && c.G is >= -0.0005 and <= 1.0005 && c.B is >= -0.0005 and <= 1.0005;

    private static Colour FromRgb((double R, double G, double B) c) => Rgb(
        (byte)Math.Round(Math.Clamp(c.R, 0, 1) * 255), (byte)Math.Round(Math.Clamp(c.G, 0, 1) * 255), (byte)Math.Round(Math.Clamp(c.B, 0, 1) * 255));

    /// <summary>OKLab lightness, 0 (black) to 1 (white).</summary>
    public double Lightness => Lab().L;

    /// <summary>The colour at OKLab lightness <paramref name="target"/>, its hue kept and its chroma lowered only as far as
    /// sRGB needs.</summary>
    public Colour WithLightness(double target)
    {
        (_, double a, double b) = Lab();
        for (int i = 0; i < 40; i++)
        {
            var c = FromLab(target, a, b);
            if (InGamut(c))
            {
                return FromRgb(c);
            }
            a *= 0.93;
            b *= 0.93;
        }
        return FromRgb(FromLab(target, 0, 0));
    }

    /// <summary>Lighter by <paramref name="delta"/> (darker if negative).</summary>
    public Colour Shift(double delta) => WithLightness(Math.Clamp(Lightness + delta, 0, 1));

    /// <summary>This colour <paramref name="t"/> of the way to <paramref name="other"/>, in OKLab.</summary>
    public Colour Mix(Colour other, double t)
    {
        var p = Lab();
        var q = other.Lab();
        return FromRgb(FromLab(p.L + (q.L - p.L) * t, p.A + (q.A - p.A) * t, p.B + (q.B - p.B) * t));
    }

    // ---- contrast ----

    /// <summary>WCAG's relative luminance.</summary>
    public double Luminance => 0.2126 * Linear(R / 255.0) + 0.7152 * Linear(G / 255.0) + 0.0722 * Linear(B / 255.0);

    /// <summary>This colour, with its opacity, laid over an opaque ground.</summary>
    public Colour Over(Colour ground)
    {
        double a = A / 255.0;
        return Rgb(
            (byte)Math.Round(R * a + ground.R * (1 - a)), (byte)Math.Round(G * a + ground.G * (1 - a)), (byte)Math.Round(B * a + ground.B * (1 - a)));
    }

    /// <summary>WCAG's contrast ratio of this colour read on a ground (1 to 21).</summary>
    public double Contrast(Colour ground)
    {
        double a = Over(ground).Luminance, b = ground.Luminance;
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>CIELAB's L*, 0 to 100: how far apart two grounds look.</summary>
    public double Cielab
    {
        get
        {
            double y = Luminance;
            return y > 216.0 / 24389 ? 116 * Math.Cbrt(y) - 16 : y * 24389 / 27;
        }
    }

    /// <summary>The colour moved away from its grounds in lightness (lighter on a dark theme, darker on a light one) until it
    /// reads on each of them at <paramref name="least"/>:1.</summary>
    public Colour Legible(IEnumerable<Colour> grounds, double least, bool dark)
    {
        Colour[] on = [.. grounds];
        Colour colour = this;
        double step = dark ? 0.006 : -0.006;
        for (int i = 0; i < 200; i++)
        {
            if (on.All(ground => colour.Contrast(ground) >= least))
            {
                return colour;
            }
            colour = colour.Shift(step);
        }
        return colour;
    }

    public Colour Legible(double least, bool dark, params Colour[] grounds) => Legible(grounds, least, dark);
}

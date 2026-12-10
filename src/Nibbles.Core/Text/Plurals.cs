namespace Nibbles.Core.Text;

/// <summary>A count with its noun, said once for every place that counts things ("1 match", "3 matches").</summary>
public static class Plurals
{
    /// <summary>The count and <paramref name="one"/> where it is 1, else the count and <paramref name="many"/>.</summary>
    public static string Of(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";
}

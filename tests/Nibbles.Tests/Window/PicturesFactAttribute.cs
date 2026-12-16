using Xunit;

namespace Nibbles.Tests.Window;

/// <summary>A test that makes the README's pictures: skipped, saying why, unless <c>NIBBLES_PICTURES</c> names the folder the
/// pictures go to (<c>scripts/pictures.ps1</c> sets it). It runs nothing and writes nothing otherwise, so the ordinary suite
/// never touches the repository's pictures.</summary>
public sealed class PicturesFactAttribute : FactAttribute
{
    public const string Variable = "NIBBLES_PICTURES";

    public PicturesFactAttribute()
    {
        if (Folder is null)
        {
            Skip = "set by scripts/pictures.ps1";
        }
    }

    /// <summary>Where the pictures are written, or null where this run does not make them.</summary>
    public static string? Folder => Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } set ? set : null;
}

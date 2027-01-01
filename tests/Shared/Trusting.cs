using Nibbles.Core.State;
using Nibbles.Core.Trust;

namespace Nibbles.Tests;

/// <summary>Trust for a test, given as a person gives it: a list of the test's own, and the ordinary Trust answer. There is
/// nothing that trusts everything.</summary>
internal static class Trusting
{
    /// <summary>A list of trusted folders in a file of its own.</summary>
    /// <param name="home">The home folder; a folder of its own where the test names none, never the person's.</param>
    /// <param name="keptIn">Where the file goes; a temporary folder where the test names none.</param>
    public static TrustedFolders Folders(Func<string>? home = null, string? keptIn = null)
    {
        string own = keptIn ?? Directory.CreateTempSubdirectory("nibbles-trust-").FullName;
        string stand = Path.Combine(own, "home");
        return new TrustedFolders(new KeptFile(Path.Combine(own, "trust.json")), home ?? (() => stand));
    }

    /// <summary>Answers Trust for a folder that is there, and gives its grant.</summary>
    public static TrustGrant Trust(this TrustedFolders trust, string folder)
    {
        TrustPlace place = trust.Look(folder).Place ?? throw new InvalidOperationException($"{folder} cannot be asked about.");
        trust.Answer(place, TrustAnswer.Trust);
        return trust.Look(folder).Grant ?? throw new InvalidOperationException($"{folder} is not trusted after Trust.");
    }
}

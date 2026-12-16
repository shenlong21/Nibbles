using System.Text;
using Xunit;
using Nibbles.Core.Files;
using Nibbles.Core.Text;

namespace Nibbles.UnitTests;

public sealed class TextFileTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-test-").FullName;

    public void Dispose() => Directory.Delete(folder, true);

    private string Make(byte[] bytes)
    {
        string path = Path.Combine(folder, "file.txt");
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Theory]
    [InlineData("a\r\nb\r\n", "UTF-8", new byte[0])]
    [InlineData("a\nhéllo 漢\n", "UTF-8", new byte[0])]
    [InlineData("a\r\nb\n", "UTF-8 BOM", new byte[] { 0xEF, 0xBB, 0xBF })]
    public void SavingUnchangedTextKeepsEveryByte(string text, string name, byte[] mark)
    {
        byte[] bytes = [.. mark, .. Encoding.UTF8.GetBytes(text)];
        string path = Make(bytes);

        (TextFile file, string read) = TextFile.Load(path);

        Assert.Equal(text, read);
        Assert.Equal(name, file.EncodingName);
        Assert.Equal(SaveResult.Saved, file.Save(read));
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    private static byte[] Marked(byte[] mark, string text, Encoding encoding) => [.. mark, .. encoding.GetBytes(text)];

    private static readonly Encoding Utf32Le = new UTF32Encoding(false, true, true);

    public static TheoryData<string, byte[], int> RoundTrips()
    {
        byte[] everyByte = [.. Enumerable.Range(0, 256).Select(i => (byte)i)];
        // A UTF-8 sequence cut short, so the file is not UTF-8 and is read as Windows-1252.
        byte[] badUtf8 = [.. "caf"u8, 0xE9, .. " au lait\r\n"u8];
        return new TheoryData<string, byte[], int>
        {
            { "UTF-8", Encoding.UTF8.GetBytes("a\nhéllo 漢\n"), 0 },
            { "UTF-8 with a mark", Marked([0xEF, 0xBB, 0xBF], "a\r\nb\r\n", Encoding.UTF8), 0 },
            { "UTF-16 LE", Marked([0xFF, 0xFE], "a\r\nb 漢\r\n", Encoding.Unicode), 0 },
            { "UTF-16 BE", Marked([0xFE, 0xFF], "a\r\nb 漢\r\n", Encoding.BigEndianUnicode), 0 },
            { "UTF-32 LE", Marked([0xFF, 0xFE, 0x00, 0x00], "a\nb 😀\n", Utf32Le), 0 },
            { "Windows-1252, every byte", everyByte, 1252 },
            { "LF", "a\nb\nc\n"u8.ToArray(), 0 },
            { "CRLF", "a\r\nb\r\nc\r\n"u8.ToArray(), 0 },
            { "CR", "a\rb\rc\r"u8.ToArray(), 0 },
            { "mixed endings", "a\r\nb\nc\rd\r\n\ne"u8.ToArray(), 0 },
            { "no final newline", "a\r\nb  "u8.ToArray(), 0 },
            { "UTF-8 with a bad sequence", badUtf8, 0 },
        };
    }

    [Theory]
    [MemberData(nameof(RoundTrips))]
    public void Read_then_Encode_gives_back_the_same_bytes(string what, byte[] bytes, int codePage)
    {
        Encoding? named = codePage == 0 ? null : TextFile.Encodings.Single(e => e.CodePage == codePage);

        (Encoding encoding, string text) = TextFile.Read(bytes, named);

        Assert.True(bytes.SequenceEqual(TextFile.Encode(text, encoding)), $"{what} did not come back byte for byte");
    }

    [Fact]
    public void A_bad_UTF8_sequence_is_read_as_Windows_1252()
    {
        (Encoding encoding, string text) = TextFile.Read([.. "caf"u8, 0xE9]);

        Assert.Equal("Windows-1252", TextFile.NameOf(encoding));
        Assert.Equal("café", text);
    }

    [Fact]
    public void Encode_throws_for_a_character_the_encoding_cannot_take_and_never_writes_a_question_mark()
    {
        Encoding western = TextFile.Encodings.Single(e => e.CodePage == 1252);

        Assert.ThrowsAny<EncoderFallbackException>(() => TextFile.Encode("漢", western));
    }

    [Fact]
    public void Utf16IsKept()
    {
        byte[] bytes = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("a\r\n")];
        string path = Make(bytes);

        (TextFile file, string text) = TextFile.Load(path);
        file.Save(text);

        Assert.Equal("UTF-16 LE", file.EncodingName);
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void BytesThatAreNotUtf8AreReadAsWindows1252AndKept()
    {
        byte[] bytes = [(byte)'c', (byte)'a', (byte)'f', 0xE9];
        string path = Make(bytes);

        (TextFile file, string text) = TextFile.Load(path);
        file.Save(text);

        Assert.Equal("café", text);
        Assert.Equal("Windows-1252", file.EncodingName);
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void ACharacterTheEncodingCannotHoldIsRefusedAndTheFileLeftAlone()
    {
        byte[] bytes = [0xE9];
        string path = Make(bytes);
        (TextFile file, _) = TextFile.Load(path);

        Assert.Throws<EncoderFallbackException>(() => file.Save("漢"));
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void AChangeMadeElsewhereIsNotOverwritten()
    {
        string path = Make("one"u8.ToArray());
        (TextFile file, _) = TextFile.Load(path);
        File.WriteAllText(path, "theirs");

        Assert.Equal(SaveResult.ChangedOnDisk, file.Save("mine"));
        Assert.Equal("theirs", File.ReadAllText(path));
    }

    [Fact]
    public void ADeletedFileIsNotRecreated()
    {
        string path = Make("one"u8.ToArray());
        (TextFile file, _) = TextFile.Load(path);
        File.Delete(path);

        Assert.Equal(SaveResult.ChangedOnDisk, file.Save("mine"));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void SavingTwiceWorksAndLeavesNoTemporaryFiles()
    {
        string path = Make("one"u8.ToArray());
        (TextFile file, _) = TextFile.Load(path);

        Assert.Equal(SaveResult.Saved, file.Save("two"));
        Assert.Equal(SaveResult.Saved, file.Save("three"));
        Assert.Equal([path], Directory.GetFiles(folder));
    }

    [Fact]
    public void ABinaryFileIsRefused() =>
        Assert.Throws<InvalidDataException>(() => TextFile.Load(Make([1, 0, 2])));

    /// <summary>Every caller (opening, reloading, the diff) catches <see cref="InvalidDataException"/>; anything else thrown
    /// here closed the window.</summary>
    [Theory]
    [InlineData(new byte[] { 0xEF, 0xBB, 0xBF, 0x61, 0xFF, 0x62 })]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x00, 0xD8, 0x61, 0x00 })]
    [InlineData(new byte[] { 0xFE, 0xFF, 0xD8, 0x00, 0x00, 0x61 })]
    [InlineData(new byte[] { 0xFF, 0xFE, 0x00, 0x00, 0x00, 0x00, 0x11, 0x00 })]
    public void AByteOrderMarkFollowedByWhatIsNotThatEncodingIsNotTextAndNeverCrashes(byte[] bytes) =>
        Assert.Throws<InvalidDataException>(() => TextFile.Load(Make(bytes)));

    [Theory]
    [InlineData("a\r\nb\r\n", "CRLF")]
    [InlineData("a\nb\n", "LF")]
    [InlineData("a\r\nb\n", "Mixed")]
    public void LineEndingsAreNamed(string text, string expected) =>
        Assert.Equal(expected, Workspace.LineEndings(text));

    [Fact]
    public void TheBranchIsReadFromAParentFolder()
    {
        Directory.CreateDirectory(Path.Combine(folder, ".git"));
        File.WriteAllText(Path.Combine(folder, ".git", "HEAD"), "ref: refs/heads/feature/x\n");
        string child = Directory.CreateDirectory(Path.Combine(folder, "sub")).FullName;

        Assert.Equal("feature/x", Workspace.Branch(child));
    }
}

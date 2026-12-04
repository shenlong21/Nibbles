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

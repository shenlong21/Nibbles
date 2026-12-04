using Xunit;
using Nibbles.Core.State;

namespace Nibbles.UnitTests;

public sealed class SessionTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("nibbles-session-").FullName;

    private string File_ => Path.Combine(folder, "state", "session.json");

    public void Dispose() => Directory.Delete(folder, true);

    [Fact]
    public void WhatWasOpenComesBack()
    {
        Session session = new() { Layout = new WindowLayout(Width: 900, Maximized: true) };
        session.Remember(@"C:\work\one", new FolderState([new OpenTab(@"C:\work\one\a.md", 12, true)], @"C:\work\one\a.md"));
        session.Save(File_);

        Session back = Session.Load(File_);

        Assert.Equal(@"C:\work\one", back.LastFolder);
        Assert.Equal(session.Layout, back.Layout);
        // The same folder however its name is written.
        Assert.Equal(new OpenTab(@"C:\work\one\a.md", 12, true), Assert.Single(back.For(@"c:\WORK\one\")!.Tabs));
    }

    [Fact]
    public void OnlyTheMostRecentFoldersAreKept()
    {
        Session session = new();
        for (int i = 0; i < 40; i++)
        {
            session.Remember($@"C:\p\{i}", new FolderState([], null));
        }
        session.Remember(@"C:\p\10", new FolderState([], null));
        session.Remember(@"C:\p\new", new FolderState([], null));

        Assert.Equal(30, session.Folders.Count);
        Assert.NotNull(session.For(@"C:\p\10"));
        Assert.Null(session.For(@"C:\p\11"));
    }

    [Fact]
    public void RecentFoldersAreNewestFirstWithoutRepeats()
    {
        Session session = new();
        foreach (string folder in new[] { @"C:\a", @"C:\b", @"C:\c", @"c:\A\" })
        {
            session.Remember(folder, new FolderState([], null));
        }

        Assert.Equal([@"c:\A\", @"C:\c", @"C:\b"], session.Recent);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("{\"Folders\": null, \"Layout\": null}")]
    public void ADamagedSessionStartsAfresh(string content)
    {
        string path = Path.Combine(folder, "session.json");
        File.WriteAllText(path, content);

        Session session = Session.Load(path);

        Assert.Empty(session.Folders);
        Assert.NotNull(session.Layout);
    }
}

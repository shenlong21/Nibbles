using Nibbles.Core.Files;
using Nibbles.Core.Scripts;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class ArgumentStoreTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "nibbles-store");
    private static readonly Guid Server = Guid.NewGuid();

    private readonly ArgumentStore store = new();

    private static string At(params string[] parts) => Path.Combine([Root, .. parts]);

    private static ScriptKey Local(params string[] parts) => ScriptKey.Local(At(parts));

    [Fact]
    public void They_are_kept_trimmed_and_an_empty_line_clears_them()
    {
        int changes = 0;
        store.Changed += () => changes++;

        store.Set(Local("a.ps1"), "  -x 1 ");
        store.Set(Local("a.ps1"), "-x 1");
        Assert.Equal("-x 1", store.Of(Local("a.ps1")));
        Assert.Null(store.Of(Local("b.ps1")));

        store.Set(Local("a.ps1"), "   ");
        store.Clear(Local("a.ps1"));

        Assert.Null(store.Of(Local("a.ps1")));
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Two_files_never_share_them()
    {
        store.Set(Local("a.sh"), "local");
        store.Set(ScriptKey.OnServer(Server, "/srv/a.sh"), "server");

        // Case as this system takes it for a local file, and always telling apart on a server.
        Assert.Equal(Paths.IgnoreCase ? "local" : null, store.Of(Local("A.SH")));
        Assert.Null(store.Of(ScriptKey.OnServer(Server, "/srv/A.sh")));
        Assert.Null(store.Of(ScriptKey.OnServer(Guid.NewGuid(), "/srv/a.sh")));
        Assert.Null(store.Of(ScriptKey.Local("/srv/a.sh")));
        Assert.Equal("local", store.Of(ScriptKey.Local(At("sub", "..", "a.sh"))));
    }

    [Fact]
    public void A_renamed_file_and_a_moved_folder_keep_theirs()
    {
        store.Set(Local("a.ps1"), "1");
        store.Set(Local("dir", "deep", "b.ps1"), "2");
        store.Set(Local("dirt", "c.ps1"), "3");

        store.Moved(At("a.ps1"), At("z.ps1"));
        store.Moved(At("dir"), At("other"));

        Assert.Equal("1", store.Of(Local("z.ps1")));
        Assert.Null(store.Of(Local("a.ps1")));
        Assert.Equal("2", store.Of(Local("other", "deep", "b.ps1")));
        Assert.Null(store.Of(Local("dir", "deep", "b.ps1")));
        Assert.Equal("3", store.Of(Local("dirt", "c.ps1")));
    }

    [Fact]
    public void A_rename_of_case_alone_keeps_them()
    {
        store.Set(Local("a.ps1"), "1");

        store.Moved(At("a.ps1"), At("A.ps1"));

        Assert.Equal("1", store.Of(Local("A.ps1")));
    }

    [Fact]
    public void A_file_never_takes_up_a_vanished_ones()
    {
        // b.ps1 was deleted outside the app, and a file with none takes its name.
        store.Set(Local("b.ps1"), "old");
        store.Set(Local("kept", "x.sh"), "old");
        int changes = 0;
        store.Changed += () => changes++;

        store.Moved(At("a.ps1"), At("b.ps1"));
        store.Moved(At("from"), At("kept"));

        Assert.Null(store.Of(Local("b.ps1")));
        Assert.Null(store.Of(Local("kept", "x.sh")));
        Assert.Equal(2, changes);
    }

    [Fact]
    public void A_deleted_file_or_folder_loses_them()
    {
        store.Set(Local("a.ps1"), "1");
        store.Set(Local("dir", "b.ps1"), "2");
        store.Set(Local("c.ps1"), "3");
        store.Set(ScriptKey.OnServer(Server, At("a.ps1")), "server");

        store.Removed(At("a.ps1"));
        store.Removed(At("dir"));

        Assert.Null(store.Of(Local("a.ps1")));
        Assert.Null(store.Of(Local("dir", "b.ps1")));
        Assert.Equal("3", store.Of(Local("c.ps1")));
        Assert.Equal("server", store.Of(ScriptKey.OnServer(Server, At("a.ps1"))));
    }

    [Fact]
    public void A_servers_page_moves_its_own_one_by_one()
    {
        ScriptKey old = ScriptKey.OnServer(Server, "/srv/a.sh");
        ScriptKey next = ScriptKey.OnServer(Server, "/srv/b.sh");
        store.Set(old, "1");
        store.Set(Local("a.sh"), "local");

        Assert.Equal([old], store.KeysOf(Server));
        store.Move(old, next);
        store.Move(old, next);

        Assert.Equal([next], store.KeysOf(Server));
        Assert.Equal("1", store.Of(next));
    }
}

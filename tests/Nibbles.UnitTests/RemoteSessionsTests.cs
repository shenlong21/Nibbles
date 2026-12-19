using Nibbles.Core.Remote;
using Nibbles.Testing;
using Xunit;

namespace Nibbles.UnitTests;

public sealed class RemoteSessionsTests : IDisposable
{
    private readonly ServerRig rig = new();
    private readonly RemoteSessions sessions;

    public RemoteSessionsTests() => sessions = new RemoteSessions(rig.Server, _ => Task.FromResult<RemoteLogin?>(rig.Login()));

    private FakeServer Server => rig.Server;

    public void Dispose()
    {
        sessions.Dispose();
        rig.Dispose();
    }

    [Fact]
    public async Task One_link_a_connection_however_many_hold_it()
    {
        Server.AddFolder("/home/user/src");
        RemoteSession page = sessions.Acquire(ServerRig.Box);
        RemoteSession file = sessions.Acquire(ServerRig.Box);
        await page.Ready;

        for (int listing = 0; listing < 10; listing++)
        {
            await page.RunAsync(link => link.ListAsync("/home/user"));
        }
        await file.RunAsync(link => link.StatAsync("/home/user/src", false, default));

        Assert.Same(page, file);
        Assert.Equal(2, page.Holders);
        Assert.Equal(1, Server.Made);
        Assert.Equal(1, Server.Authentications);
        Assert.Equal(1, Server.Logins);
        Assert.Equal(10, Server.Listings);
        Assert.Equal(RemoteState.Connected, page.State);
        Assert.Equal("/home/user", page.Home);
    }

    [Fact]
    public async Task Release_at_nought_disposes()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        sessions.Acquire(ServerRig.Box);
        await session.Ready;

        sessions.Release(session);

        Assert.NotNull(sessions.Find(ServerRig.Box.Id));
        Assert.Equal(1, session.Holders);
        await session.RunAsync(link => link.ListAsync("/home/user"));

        sessions.Release(session);

        Assert.Null(sessions.Find(ServerRig.Box.Id));
        RemoteFailure closed = await Assert.ThrowsAsync<RemoteFailure>(() => session.RunAsync(link => link.ListAsync("/home/user")));
        Assert.Equal(RemoteFailureKind.Dropped, closed.Kind);
        // Asked for again, it is a new session and a new login.
        await sessions.Acquire(ServerRig.Box).Ready;
        Assert.Equal(2, Server.Authentications);
    }

    [Fact]
    public async Task Keep_alive_is_thirty_seconds()
    {
        await sessions.Acquire(ServerRig.Box).Ready;

        Assert.Equal(TimeSpan.FromSeconds(30), RemoteTiming.KeepAlive);
        Assert.Equal(RemoteTiming.KeepAlive, Server.KeepAlive);
    }

    [Fact]
    public async Task Failed_and_dropped_never_connect_again_by_themselves()
    {
        Server.RefuseLogin = "Permission denied (publickey).";
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;

        Assert.Equal(RemoteState.Disconnected, session.State);
        Assert.Equal(RemoteFailureKind.Refused, session.Failure!.Kind);
        Assert.Equal("Permission denied (publickey).", session.Failure.Message);
        RemoteFailure listing = await Assert.ThrowsAsync<RemoteFailure>(() => session.RunAsync(link => link.ListAsync("/home/user")));
        Assert.Equal(RemoteFailureKind.Refused, listing.Kind);
        Assert.Equal(1, Server.Authentications);
        Assert.Equal(1, Server.Made);

        Server.RefuseLogin = null;
        await session.ReconnectAsync();

        Assert.Equal(RemoteState.Connected, session.State);
        Assert.Equal(2, Server.Authentications);

        Server.Drop();

        Assert.Equal(RemoteState.Disconnected, session.State);
        Assert.Equal(RemoteFailureKind.Dropped, session.Failure!.Kind);
        RemoteFailure dropped = await Assert.ThrowsAsync<RemoteFailure>(() => session.RunAsync(link => link.ListAsync("/home/user")));
        Assert.Equal(RemoteFailureKind.Dropped, dropped.Kind);
        Assert.Equal(2, Server.Authentications);
        Assert.Equal(2, Server.Made);

        await session.ReconnectAsync();

        Assert.Equal(RemoteState.Connected, session.State);
        Assert.Equal(3, Server.Authentications);
    }

    [Fact]
    public async Task Reconnect_while_connected_logs_in_nowhere()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;

        await session.ReconnectAsync();

        Assert.Equal(1, Server.Authentications);
    }

    [Fact]
    public async Task An_operation_waits_for_the_login_that_is_going()
    {
        Server.HoldLogins();
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        List<RemoteState> seen = [];
        session.Changed += () => seen.Add(session.State);

        Task<IReadOnlyList<RemoteEntry>> listing = session.RunAsync(link => link.ListAsync("/home/user"));

        Assert.Equal(RemoteState.Connecting, session.State);
        Assert.False(listing.IsCompleted);

        Server.ReleaseLogins();
        await listing;

        Assert.Equal(RemoteState.Connected, session.State);
        Assert.Equal([RemoteState.Connected], seen);
    }

    [Fact]
    public async Task A_login_the_person_cancels_is_a_refusal_and_asks_the_server_nothing()
    {
        using RemoteSessions cancelling = new(Server, _ => Task.FromResult<RemoteLogin?>(null));
        RemoteSession session = cancelling.Acquire(ServerRig.Box);
        await session.Ready;

        Assert.Equal(RemoteState.Disconnected, session.State);
        Assert.Equal(RemoteFailureKind.Refused, session.Failure!.Kind);
        Assert.Equal(0, Server.Attempts);
    }

    [Fact]
    public async Task Names_are_read_from_the_server_once_a_login()
    {
        Server.AddFile("/etc/passwd", "root:x:0:0:\nme:x:1000:1000:\n");
        Server.AddFile("/etc/group", "root:x:0:\nstaff:x:1000:\n");
        RemoteSession session = sessions.Acquire(ServerRig.Box);

        UserNames first = await session.NamesAsync();
        UserNames second = await session.NamesAsync();

        Assert.Same(first, second);
        Assert.Equal("me", first.User(1000));
        Assert.Equal("staff", first.Group(1000));
        Assert.Equal(2, Server.Reads);
    }

    [Fact]
    public async Task Names_the_server_does_not_give_stay_numbers()
    {
        Server.DenyRead("/etc/passwd");
        RemoteSession session = sessions.Acquire(ServerRig.Box);

        UserNames names = await session.NamesAsync();

        Assert.Equal("1000", names.User(1000));
    }

    [Fact]
    public async Task The_command_login_is_made_once_on_first_use_and_shared_by_every_call()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;
        Assert.Equal(0, Server.CommandLogins);

        await session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100));
        await session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100));

        Assert.Equal(1, Server.CommandLogins);
        Assert.Equal(1, Server.Logins);
        // The sessions' one login to SFTP, and one more for the commands: two alerts, never one a call.
        Assert.Equal(2, Server.Authentications);
    }

    [Fact]
    public async Task A_refused_command_login_fails_that_call_and_leaves_the_page_connected_and_never_retries()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;
        Server.RefuseLogin = "Permission denied (publickey).";

        RemoteFailure failed = await Assert.ThrowsAsync<RemoteFailure>(() => session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100)));

        Assert.Equal(RemoteFailureKind.Refused, failed.Kind);
        Assert.Equal(RemoteState.Connected, session.State);
        await session.RunAsync(link => link.ListAsync("/home/user"));
        Assert.Equal(0, Server.CommandLogins);
    }

    [Fact]
    public async Task A_drop_of_either_login_is_the_sessions_drop_and_Reconnect_logs_in_sftp_alone()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;
        await session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100));

        Server.Drop();

        await session.ReconnectAsync();
        Assert.Equal(RemoteState.Connected, session.State);
        Assert.Equal(2, Server.Logins);
        Assert.Equal(1, Server.CommandLogins);
        await session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100));
        Assert.Equal(2, Server.CommandLogins);
    }

    [Fact]
    public async Task Close_wipes_the_sudo_password_a_drop_keeps_it()
    {
        RemoteSession session = sessions.Acquire(ServerRig.Box);
        await session.Ready;
        SudoPassword password = new("hunter2");
        session.Sudo.Hold(password);
        session.Sudo.NoPassword = false;
        await session.RunWithCommandsAsync((_, commands) => commands.RunAsync(SudoCommand.Probe(), default, 100));

        Server.Drop();
        await session.ReconnectAsync();

        Assert.True(session.Sudo.HasPassword);
        Assert.False(password.IsWiped);

        sessions.Release(session);

        Assert.False(session.Sudo.HasPassword);
        Assert.True(password.IsWiped);
        Assert.Null(session.Sudo.NoPassword);
    }
}

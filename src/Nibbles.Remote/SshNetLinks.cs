using Nibbles.Core.Remote;

namespace Nibbles.Remote;

/// <summary>Makes the links over SSH.NET: what the App gives <c>RemoteSessions</c>.</summary>
public sealed class SshNetLinks : IRemoteLinks
{
    public IRemoteLink Make(Connection connection) => new SshNetLink(connection);

    public IRemoteCommands MakeCommands(Connection connection) => new SshNetCommands(connection);
}

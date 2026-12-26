using MythByte.Shared.Network;

namespace MythByte.Client.Connections;

public interface IGameConnection
{
    GameConnectionStatus Status { get; }
    ConnectRejected? Rejection { get; }
    void Connect();
    void Poll();
    void Disconnect();
}

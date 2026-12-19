using MythByte.Networking.Packets;
using MythByte.Shared.Network;

namespace MythByte.Networking.Transport;

public interface IServerTransport : IDisposable
{
    Func<ConnectRequest?, ConnectRejected?>? Approve { get; set; }
    event Action<int, ConnectRequest>? Connected;
    event Action<int, DisconnectCause>? Disconnected;
    event Action<int, PacketReadResult>? PacketReceived;
    bool IsRunning { get; }
    int PendingCount { get; }
    void Start(int port, int disconnectTimeoutMilliseconds);
    void Poll();
    void Send(int peerId, IPacket packet);
    void Disconnect(int peerId, ConnectRejected reason);
    void Stop(ConnectRejected reason);
}

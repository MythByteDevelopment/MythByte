using MythByte.Networking.Packets;
using MythByte.Shared.Network;

namespace MythByte.Networking.Transport;

public interface IClientTransport : IDisposable
{
    event Action? Connected;
    event Action<DisconnectCause, ConnectRejected?>? Disconnected;
    event Action<PacketReadResult>? PacketReceived;
    bool IsConnected { get; }
    void Connect(string host, int port, ConnectRequest request, int disconnectTimeoutMilliseconds);
    void Poll();
    void Send(IPacket packet);
    void Disconnect();
}

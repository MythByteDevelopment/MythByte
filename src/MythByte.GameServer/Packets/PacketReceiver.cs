using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.GameServer.Connections;
using MythByte.GameServer.Options;
using MythByte.Networking.Packets;
using MythByte.Networking.Transport;
using MythByte.Shared.Network;

namespace MythByte.GameServer.Packets;

public class PacketReceiver(
    IServerTransport transport,
    IConnectionManager connections,
    IPacketHandlers handlers,
    IOptions<GameServerOptions> options,
    TimeProvider time,
    ILogger<PacketReceiver> logger) : IPacketReceiver
{
    private readonly Dictionary<int, PacketRateLimiter> _limiters = [];

    public void Receive(int peerId, PacketReadResult result)
    {
        var connection = connections.Find(peerId);
        if (connection is null)
            return;

        if (!Allow(connection))
            return;

        if (result.Packet is not { } packet)
        {
            logger.LogWarning("Dropped {Error} packet of {Size} bytes from network id {NetworkId}", result.Error, result.Size, connection.NetworkId);
            return;
        }

        if (PacketTypes.DirectionOf(packet.Type) != PacketDirection.ClientToServer)
        {
            logger.LogWarning("Dropped server-only {PacketType} packet from network id {NetworkId}", packet.Type, connection.NetworkId);
            return;
        }

        try
        {
            if (!handlers.TryHandle(connection, packet))
                logger.LogDebug("No handler for {PacketType} from network id {NetworkId}", packet.Type, connection.NetworkId);
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning("Dropped invalid {PacketType} packet from network id {NetworkId}: {Reason}", packet.Type, connection.NetworkId, exception.Message);
        }
    }

    public void Forget(int peerId) => _limiters.Remove(peerId);

    private bool Allow(PlayerConnection connection)
    {
        if (!_limiters.TryGetValue(connection.PeerId, out var limiter))
        {
            limiter = new PacketRateLimiter(options.Value.MaxPacketsPerSecond, options.Value.ThrottledSecondsBeforeKick);
            _limiters[connection.PeerId] = limiter;
        }

        switch (limiter.Register(time.GetUtcNow()))
        {
            case RateLimitDecision.Allowed:
                return true;
            case RateLimitDecision.Throttled:
                logger.LogWarning("Throttled network id {NetworkId}: more than {Max} packets per second", connection.NetworkId, options.Value.MaxPacketsPerSecond);
                return false;
            case RateLimitDecision.Kick:
                logger.LogWarning("Kicked network id {NetworkId}: too many packets for {Seconds} seconds in a row", connection.NetworkId, options.Value.ThrottledSecondsBeforeKick);
                transport.Disconnect(connection.PeerId, new ConnectRejected(RejectReason.TooManyPackets, "You were disconnected for sending too many packets."));
                return false;
            default:
                return false;
        }
    }
}

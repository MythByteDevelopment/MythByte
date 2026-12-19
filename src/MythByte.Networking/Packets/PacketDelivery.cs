using LiteNetLib;
using MythByte.Shared.Network;

namespace MythByte.Networking.Packets;

public static class PacketDelivery
{
    private static readonly HashSet<PacketType> Sequenced =
    [
        PacketType.PlayerInput,
        PacketType.PlayerMoved,
        PacketType.WorldSnapshot,
        PacketType.EntityUpdated
    ];

    public static DeliveryMethod For(PacketType type) => Sequenced.Contains(type) ? DeliveryMethod.Sequenced : DeliveryMethod.ReliableOrdered;
}

using LiteNetLib;
using MythByte.Networking.Packets;
using MythByte.Shared.Network;

namespace MythByte.UnitTests.Networking;

public class PacketTypesTests
{
    [Theory]
    [InlineData(PacketType.Authenticate)]
    [InlineData(PacketType.PlayerInput)]
    [InlineData(PacketType.ChooseBattleAction)]
    [InlineData(PacketType.TradeOffer)]
    [InlineData(PacketType.ChatSend)]
    public void DirectionOf_ClientRequest_IsClientToServer(PacketType type)
    {
        Assert.Equal(PacketDirection.ClientToServer, PacketTypes.DirectionOf(type));
    }

    [Theory]
    [InlineData(PacketType.AuthenticateResult)]
    [InlineData(PacketType.WorldSnapshot)]
    [InlineData(PacketType.BattleTurnResult)]
    [InlineData(PacketType.TradeCompleted)]
    [InlineData(PacketType.ChatMessage)]
    public void DirectionOf_ServerMessage_IsServerToClient(PacketType type)
    {
        Assert.Equal(PacketDirection.ServerToClient, PacketTypes.DirectionOf(type));
    }

    [Fact]
    public void DirectionOf_UnknownType_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PacketTypes.DirectionOf((PacketType)250));
    }

    [Theory]
    [InlineData(PacketType.PlayerInput)]
    [InlineData(PacketType.PlayerMoved)]
    [InlineData(PacketType.WorldSnapshot)]
    [InlineData(PacketType.EntityUpdated)]
    public void DeliveryFor_Movement_IsSequenced(PacketType type)
    {
        Assert.Equal(DeliveryMethod.Sequenced, PacketDelivery.For(type));
    }

    [Theory]
    [InlineData(PacketType.ChooseBattleAction)]
    [InlineData(PacketType.BattleTurnResult)]
    [InlineData(PacketType.TradeOffer)]
    [InlineData(PacketType.TradeConfirm)]
    [InlineData(PacketType.ChatSend)]
    public void DeliveryFor_BattleTradeAndOther_IsReliableOrdered(PacketType type)
    {
        Assert.Equal(DeliveryMethod.ReliableOrdered, PacketDelivery.For(type));
    }

    [Fact]
    public void SequencedPackets_FitInMinimumMtu()
    {
        var snapshot = new MythByte.Shared.Network.Packets.WorldSnapshot(uint.MaxValue,
            Enumerable.Range(1, Protocol.MaxSnapshotEntities).Select(id => new MythByte.Shared.Network.Packets.EntityState(id, int.MaxValue, int.MaxValue, Direction.Down)).ToList());

        var size = PacketSerializer.ToBytes(snapshot).Length;

        Assert.True(size <= NetConstants.InitialMtu - NetConstants.HeaderSize, $"Snapshot is {size} bytes.");
    }
}

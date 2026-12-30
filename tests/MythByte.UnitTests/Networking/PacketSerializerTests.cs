using LiteNetLib.Utils;
using MythByte.Networking.Packets;
using MythByte.Shared.Network;
using MythByte.Shared.Network.Packets;

namespace MythByte.UnitTests.Networking;

public class PacketSerializerTests
{
    [Fact]
    public void Samples_CoverEveryPacketType()
    {
        var sampled = PacketSamples.All.Select(packet => packet.Type).Order();

        Assert.Equal(Enum.GetValues<PacketType>().Order(), sampled);
    }

    [Fact]
    public void Supports_EveryPacketType_IsTrue()
    {
        var unsupported = Enum.GetValues<PacketType>().Where(type => !PacketSerializer.Supports(type));

        Assert.Empty(unsupported);
    }

    [Theory]
    [MemberData(nameof(PacketSamples.Data), MemberType = typeof(PacketSamples))]
    public void Read_WrittenPacket_RoundTrips(IPacket packet)
    {
        var bytes = PacketSerializer.ToBytes(packet);

        var result = PacketSerializer.Read(bytes);

        Assert.Equal(PacketError.None, result.Error);
        Assert.Equal(bytes.Length, result.Size);
        Assert.IsType(packet.GetType(), result.Packet);
        Assert.Equivalent(packet, result.Packet, strict: true);
    }

    [Theory]
    [MemberData(nameof(PacketSamples.Data), MemberType = typeof(PacketSamples))]
    public void Read_PacketMissingLastByte_IsMalformed(IPacket packet)
    {
        var bytes = PacketSerializer.ToBytes(packet);

        var result = PacketSerializer.Read(bytes[..^1]);

        Assert.Equal(PacketError.Malformed, result.Error);
        Assert.Null(result.Packet);
    }

    [Fact]
    public void Read_PacketWithTrailingBytes_IsMalformed()
    {
        var bytes = PacketSerializer.ToBytes(new EquipCompanion(1)).Append((byte)0).ToArray();

        var result = PacketSerializer.Read(bytes);

        Assert.Equal(PacketError.Malformed, result.Error);
    }

    [Fact]
    public void Read_EmptyData_IsEmpty()
    {
        var result = PacketSerializer.Read([]);

        Assert.Equal(PacketError.Empty, result.Error);
    }

    [Fact]
    public void Read_UnknownType_IsUnknownType()
    {
        var result = PacketSerializer.Read([255, 1, 2]);

        Assert.Equal(PacketError.UnknownType, result.Error);
    }

    [Fact]
    public void Read_ExactlyMaxSize_IsNotTooLarge()
    {
        var bytes = new byte[Protocol.MaxPacketBytes];
        bytes[0] = (byte)PacketType.ChatSend;

        var result = PacketSerializer.Read(bytes);

        Assert.NotEqual(PacketError.TooLarge, result.Error);
    }

    [Fact]
    public void Read_AboveMaxSize_IsTooLargeWithSize()
    {
        var bytes = new byte[Protocol.MaxPacketBytes + 1];
        bytes[0] = (byte)PacketType.ChatSend;

        var result = PacketSerializer.Read(bytes);

        Assert.Equal(PacketError.TooLarge, result.Error);
        Assert.Equal(Protocol.MaxPacketBytes + 1, result.Size);
    }

    [Fact]
    public void Read_ListCountLongerThanPacket_IsMalformed()
    {
        var writer = new NetDataWriter();
        writer.Put((byte)PacketType.BagChanged);
        writer.Put((ushort)60000);
        writer.Put((ushort)1);
        writer.Put(4);

        var result = PacketSerializer.Read(writer.CopyData());

        Assert.Equal(PacketError.Malformed, result.Error);
    }

    [Fact]
    public void Read_StringLengthLongerThanPacket_IsMalformed()
    {
        var writer = new NetDataWriter();
        writer.Put((byte)PacketType.ChatSend);
        writer.Put((ushort)500);
        writer.Put((byte)'a');

        var result = PacketSerializer.Read(writer.CopyData());

        Assert.Equal(PacketError.Malformed, result.Error);
    }

    [Fact]
    public void Read_UnknownEnumValue_ReadsAndLeavesItToValidation()
    {
        var bytes = PacketSerializer.ToBytes(new PlayerInput(1, Direction.Up));
        bytes[^1] = 99;

        var result = PacketSerializer.Read(bytes);

        var packet = Assert.IsType<PlayerInput>(result.Packet);
        Assert.Throws<ArgumentException>(() => packet.Validate());
    }

    [Fact]
    public void ToBytes_PacketAboveMaxSize_ThrowsArgumentException()
    {
        var packet = new DialogueShown("Bard", new string('a', Protocol.MaxPacketBytes));

        Assert.Throws<ArgumentException>(() => PacketSerializer.ToBytes(packet));
    }
}

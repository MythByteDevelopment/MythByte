namespace MythByte.Shared.Network.Packets;

public sealed record TradeRequest(int TargetNetworkId) : IPacket
{
    public PacketType Type => PacketType.TradeRequest;
}

public sealed record TradeRequested(int TradeId, int FromNetworkId, string FromName) : IPacket
{
    public PacketType Type => PacketType.TradeRequested;
}

public sealed record TradeRespond(int TradeId, bool Accept) : IPacket
{
    public PacketType Type => PacketType.TradeRespond;
}

public sealed record TradeOffer(int TradeId, IReadOnlyList<byte> CompanionSlots, IReadOnlyList<BagItem> Items, int Money) : IPacket
{
    public PacketType Type => PacketType.TradeOffer;
}

public sealed record TradeOfferUpdated(int TradeId, int OwnerNetworkId, IReadOnlyList<TradeCompanion> Companions, IReadOnlyList<BagItem> Items, int Money) : IPacket
{
    public PacketType Type => PacketType.TradeOfferUpdated;
}

public sealed record TradeConfirm(int TradeId) : IPacket
{
    public PacketType Type => PacketType.TradeConfirm;
}

public sealed record TradeConfirmed(int TradeId, int NetworkId) : IPacket
{
    public PacketType Type => PacketType.TradeConfirmed;
}

public sealed record TradeCancel(int TradeId) : IPacket
{
    public PacketType Type => PacketType.TradeCancel;
}

public sealed record TradeCancelled(int TradeId, string Message) : IPacket
{
    public PacketType Type => PacketType.TradeCancelled;
}

public sealed record TradeCompleted(int TradeId) : IPacket
{
    public PacketType Type => PacketType.TradeCompleted;
}

namespace MythByte.Shared.Network.Packets;

public sealed record WildEncounterStarted(int BattleId, ushort SpeciesId, byte Level) : IPacket
{
    public PacketType Type => PacketType.WildEncounterStarted;
}

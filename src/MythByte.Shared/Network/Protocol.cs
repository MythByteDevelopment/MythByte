namespace MythByte.Shared.Network;

public static class Protocol
{
    public const int Version = 3;
    public const int ClientVersionMaxLength = 32;
    public const int MessageMaxLength = 200;
    public const int MaxPacketBytes = 2048;
    public const int TicketMaxLength = 128;
    public const int MapHashMaxLength = 64;
    public const int DialogueMaxLength = 500;
    public const int MaxSnapshotEntities = 32;
    public const int MaxTeamMembers = 10;
    public const int MaxBagItems = 100;
    public const int MaxTradeCompanions = 10;
    public const int MaxTradeItems = 20;
    public const int MaxBattleEvents = 16;
}

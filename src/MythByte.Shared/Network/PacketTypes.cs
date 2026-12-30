namespace MythByte.Shared.Network;

public static class PacketTypes
{
    private static readonly HashSet<PacketType> ClientToServer =
    [
        PacketType.Authenticate,
        PacketType.PlayerInput,
        PacketType.ChooseBattleAction,
        PacketType.EquipCompanion,
        PacketType.ReorderTeam,
        PacketType.RenameCompanion,
        PacketType.EquipAccessory,
        PacketType.InteractNpc,
        PacketType.InteractObject,
        PacketType.UseItem,
        PacketType.TradeRequest,
        PacketType.TradeRespond,
        PacketType.TradeOffer,
        PacketType.TradeConfirm,
        PacketType.TradeCancel,
        PacketType.ChatSend,
        PacketType.BattleChallenge,
        PacketType.BattleChallengeRespond
    ];

    public static PacketDirection DirectionOf(PacketType type)
    {
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown packet type.");

        return ClientToServer.Contains(type) ? PacketDirection.ClientToServer : PacketDirection.ServerToClient;
    }
}

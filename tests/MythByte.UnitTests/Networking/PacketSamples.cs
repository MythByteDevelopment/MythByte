using MythByte.Shared.Network;
using MythByte.Shared.Network.Packets;

namespace MythByte.UnitTests.Networking;

public static class PacketSamples
{
    public static readonly Appearance Appearance = new(1, 2, 0, 3, 4, 5, 6, 0);

    public static readonly IReadOnlyList<IPacket> All =
    [
        new Authenticate("ticket-123"),
        new AuthenticateResult(true, 4, "Welcome."),
        new PlayerInput(17, Direction.Left),
        new PlayerMoved(17, 12, -3, Direction.Left),
        new PlayerState(4, "Jochem", 2, 12, 9, Direction.Down, Appearance),
        new EquippedCompanionChanged(4, 7),
        new ChunkData(2, 1, -1, "ab12cd34"),
        new WorldSnapshot(900, [new EntityState(4, 1, 2, Direction.Up), new EntityState(5, 3, 4, Direction.Right)]),
        new EntitySpawned(5, EntityKind.Player, 0, 0, "Bram", 2, 3, 4, Direction.Right, Appearance),
        new EntityUpdated(new EntityState(5, 3, 5, Direction.Down)),
        new EntityDespawned(5),
        new WildEncounterStarted(11, 3, 5),
        new BattleStarted(11, true, 0, new BattleCompanion(7, "Mossling", 6, 20, 24), new BattleCompanion(3, "Emberkit", 5, 18, 18)),
        new ChooseBattleAction(11, 1, BattleActionType.Fight, 0),
        new BattleTurnResult(11, 1, [new BattleEvent(BattleSide.Player, BattleActionType.Fight, 0, true, 20, 8), new BattleEvent(BattleSide.Opponent, BattleActionType.Fight, 2, true, 17, 8)]),
        new BattleEnded(11, BattleOutcome.Caught, 40),
        new TeamList([new TeamMember(0, 7, "Moss", 6, 20, 24, true), new TeamMember(1, 3, "", 5, 0, 18, false)]),
        new EquipCompanion(1),
        new ReorderTeam(0, 1),
        new RenameCompanion(0, "Mossy"),
        new EquipAccessory(AccessorySlot.Hat, 9),
        new AppearanceChanged(4, Appearance),
        new InteractNpc(6),
        new InteractObject(10, 11),
        new DialogueShown("Innkeeper", "Rest your companions by the fire."),
        new BagChanged([new BagItem(1, 4), new BagItem(2, 0)]),
        new UseItem(1, 0),
        new TradeRequest(5),
        new TradeRequested(3, 4, "Jochem"),
        new TradeRespond(3, true),
        new TradeOffer(3, [0, 2], [new BagItem(1, 2)], 50),
        new TradeOfferUpdated(3, 4, [new TradeCompanion(7, "Moss", 6)], [new BagItem(1, 2)], 50),
        new TradeConfirm(3),
        new TradeConfirmed(3, 4),
        new TradeCancel(3),
        new TradeCancelled(3, "Bram cancelled the trade."),
        new TradeCompleted(3),
        new ChatSend("Hello there"),
        new ChatMessage(4, "Jochem", "Hello there"),
        new BattleChallenge(5),
        new BattleChallenged(8, 4, "Jochem"),
        new BattleChallengeRespond(8, false),
        new SocialEvent(SocialEventType.PartyJoined, 5, "Bram")
    ];

    public static IEnumerable<object[]> Data => All.Select(packet => new object[] { packet });
}

using MythByte.Shared.Network;
using MythByte.Shared.Network.Packets;
using MythByte.Shared.Validation;

namespace MythByte.UnitTests.Networking;

public class PacketValidationTests
{
    public static IEnumerable<object[]> InvalidPackets =>
    [
        [new Authenticate("")],
        [new Authenticate(new string('t', Protocol.TicketMaxLength + 1))],
        [new AuthenticateResult(true, 0, "")],
        [new PlayerInput(1, (Direction)0)],
        [new PlayerState(4, "Jo", 1, 0, 0, Direction.Down, PacketSamples.Appearance)],
        [new PlayerState(4, "Jochem", 1, 0, 0, Direction.Down, PacketSamples.Appearance with { Body = 0 })],
        [new ChunkData(1, 0, 0, "")],
        [new WorldSnapshot(1, Enumerable.Range(1, Protocol.MaxSnapshotEntities + 1).Select(id => new EntityState(id, 0, 0, Direction.Down)).ToList())],
        [new EntitySpawned(5, EntityKind.Player, 0, 0, "Bram", 1, 0, 0, Direction.Down, null)],
        [new EntitySpawned(5, (EntityKind)9, 0, 0, "Bram", 1, 0, 0, Direction.Down, null)],
        [new EntityDespawned(0)],
        [new WildEncounterStarted(1, 0, 5)],
        [new WildEncounterStarted(1, 3, 0)],
        [new BattleStarted(1, false, 0, new BattleCompanion(1, "A", 1, 1, 1), new BattleCompanion(1, "B", 1, 1, 1))],
        [new BattleStarted(1, true, 0, new BattleCompanion(1, "A", 1, 5, 4), new BattleCompanion(1, "B", 1, 1, 1))],
        [new ChooseBattleAction(1, 1, (BattleActionType)0, 0)],
        [new BattleTurnResult(1, 1, [new BattleEvent(BattleSide.Player, BattleActionType.Fight, 0, true, -1, 0)])],
        [new BattleEnded(1, (BattleOutcome)0, 0)],
        [new TeamList([new TeamMember(0, 1, "", 1, 1, 1, true), new TeamMember(0, 1, "", 1, 1, 1, false)])],
        [new TeamList([new TeamMember(0, 1, "", 1, 1, 1, true), new TeamMember(1, 1, "", 1, 1, 1, true)])],
        [new EquipCompanion(Protocol.MaxTeamMembers)],
        [new ReorderTeam(2, 2)],
        [new RenameCompanion(0, new string('n', FieldLimits.CompanionNicknameMaxLength + 1))],
        [new RenameCompanion(0, "   ")],
        [new EquipAccessory(AccessorySlot.Body, 0)],
        [new EquipAccessory((AccessorySlot)0, 1)],
        [new InteractObject(-1, 0)],
        [new DialogueShown("Bard", "")],
        [new BagChanged([new BagItem(1, -1)])],
        [new BagChanged([new BagItem(1, 1), new BagItem(1, 2)])],
        [new UseItem(0, null)],
        [new UseItem(1, Protocol.MaxTeamMembers)],
        [new TradeRequest(-3)],
        [new TradeOffer(1, [0, 0], [], 0)],
        [new TradeOffer(1, [], [new BagItem(1, 0)], 0)],
        [new TradeOffer(1, [], [], -5)],
        [new TradeOfferUpdated(1, 4, [new TradeCompanion(0, "", 1)], [], 0)],
        [new TradeCancelled(1, new string('m', Protocol.MessageMaxLength + 1))],
        [new ChatSend("   ")],
        [new ChatSend(new string('c', FieldLimits.ChatMessageMaxLength + 1))],
        [new ChatMessage(4, "Jochem", "")],
        [new BattleChallenged(1, 4, "")],
        [new SocialEvent((SocialEventType)0, 1, "Bram")]
    ];

    [Theory]
    [MemberData(nameof(PacketSamples.Data), MemberType = typeof(PacketSamples))]
    public void Validate_SamplePacket_DoesNotThrow(IPacket packet)
    {
        var exception = Record.Exception(packet.Validate);

        Assert.Null(exception);
    }

    [Theory]
    [MemberData(nameof(InvalidPackets))]
    public void Validate_InvalidPacket_ThrowsArgumentException(IPacket packet)
    {
        Assert.Throws<ArgumentException>(packet.Validate);
    }

    [Fact]
    public void Validate_EveryPacketTypeHasTypedValidateExtension()
    {
        var validated = typeof(PacketValidation).GetMethods()
            .Where(method => method.Name == nameof(PacketValidation.Validate))
            .Select(method => method.GetParameters()[0].ParameterType)
            .ToHashSet();

        var missing = PacketSamples.All.Select(packet => packet.GetType()).Where(type => !validated.Contains(type));

        Assert.Empty(missing);
    }

    [Fact]
    public void Validate_ChatAtMaxLength_DoesNotThrow()
    {
        var exception = Record.Exception(() => new ChatSend(new string('c', FieldLimits.ChatMessageMaxLength)).Validate());

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_EmptyNicknameResetsName_DoesNotThrow()
    {
        var exception = Record.Exception(() => new RenameCompanion(0, "").Validate());

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_UnequipNonBodySlot_DoesNotThrow()
    {
        var exception = Record.Exception(() => new EquipAccessory(AccessorySlot.Hat, 0).Validate());

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_LastTeamSlot_DoesNotThrow()
    {
        var exception = Record.Exception(() => new EquipCompanion(Protocol.MaxTeamMembers - 1).Validate());

        Assert.Null(exception);
    }
}

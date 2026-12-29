using LiteNetLib.Utils;
using MythByte.Shared.Network;
using MythByte.Shared.Network.Packets;

namespace MythByte.Networking.Packets;

public static class PacketSerializer
{
    private sealed record Codec(Action<PacketWriter, IPacket> Write, Func<PacketReader, IPacket> Read);

    private static readonly Dictionary<PacketType, Codec> Codecs = [];

    static PacketSerializer()
    {
        Register<Authenticate>(PacketType.Authenticate, (w, p) => w.String(p.Ticket), r => new(r.String()));
        Register<AuthenticateResult>(PacketType.AuthenticateResult, (w, p) => { w.Bool(p.Succeeded); w.Int(p.NetworkId); w.String(p.Message); }, r => new(r.Bool(), r.Int(), r.String()));

        Register<PlayerInput>(PacketType.PlayerInput, (w, p) => { w.UInt(p.Sequence); w.Enum(p.Direction); }, r => new(r.UInt(), r.Enum<Direction>()));
        Register<PlayerMoved>(PacketType.PlayerMoved, (w, p) => { w.UInt(p.LastInputSequence); w.Int(p.X); w.Int(p.Y); w.Enum(p.Facing); }, r => new(r.UInt(), r.Int(), r.Int(), r.Enum<Direction>()));
        Register<PlayerState>(PacketType.PlayerState,
            (w, p) => { w.Int(p.NetworkId); w.String(p.Name); w.UShort(p.MapId); w.Int(p.X); w.Int(p.Y); w.Enum(p.Facing); WriteAppearance(w, p.Appearance); },
            r => new(r.Int(), r.String(), r.UShort(), r.Int(), r.Int(), r.Enum<Direction>(), ReadAppearance(r)));
        Register<EquippedCompanionChanged>(PacketType.EquippedCompanionChanged, (w, p) => { w.Int(p.NetworkId); w.UShort(p.SpeciesId); }, r => new(r.Int(), r.UShort()));

        Register<ChunkData>(PacketType.ChunkData, (w, p) => { w.UShort(p.MapId); w.Int(p.ChunkX); w.Int(p.ChunkY); w.String(p.MapHash); }, r => new(r.UShort(), r.Int(), r.Int(), r.String()));
        Register<WorldSnapshot>(PacketType.WorldSnapshot, (w, p) => { w.UInt(p.Tick); w.List(p.Entities, WriteEntityState); }, r => new(r.UInt(), r.List(ReadEntityState)));

        Register<EntitySpawned>(PacketType.EntitySpawned,
            (w, p) => { w.Int(p.NetworkId); w.Enum(p.Kind); w.Int(p.OwnerNetworkId); w.UShort(p.ContentId); w.String(p.Name); w.UShort(p.MapId); w.Int(p.X); w.Int(p.Y); w.Enum(p.Facing); w.Optional(p.Appearance, WriteAppearance); },
            r => new(r.Int(), r.Enum<EntityKind>(), r.Int(), r.UShort(), r.String(), r.UShort(), r.Int(), r.Int(), r.Enum<Direction>(), r.Optional(ReadAppearance)));
        Register<EntityUpdated>(PacketType.EntityUpdated, (w, p) => WriteEntityState(w, p.State), r => new(ReadEntityState(r)));
        Register<EntityDespawned>(PacketType.EntityDespawned, (w, p) => w.Int(p.NetworkId), r => new(r.Int()));

        Register<WildEncounterStarted>(PacketType.WildEncounterStarted, (w, p) => { w.Int(p.BattleId); w.UShort(p.SpeciesId); w.Byte(p.Level); }, r => new(r.Int(), r.UShort(), r.Byte()));

        Register<BattleStarted>(PacketType.BattleStarted,
            (w, p) => { w.Int(p.BattleId); w.Bool(p.IsWild); w.Int(p.OpponentNetworkId); WriteBattleCompanion(w, p.Player); WriteBattleCompanion(w, p.Opponent); },
            r => new(r.Int(), r.Bool(), r.Int(), ReadBattleCompanion(r), ReadBattleCompanion(r)));
        Register<ChooseBattleAction>(PacketType.ChooseBattleAction, (w, p) => { w.Int(p.BattleId); w.UShort(p.Turn); w.Enum(p.Action); w.Byte(p.Argument); }, r => new(r.Int(), r.UShort(), r.Enum<BattleActionType>(), r.Byte()));
        Register<BattleTurnResult>(PacketType.BattleTurnResult, (w, p) => { w.Int(p.BattleId); w.UShort(p.Turn); w.List(p.Events, WriteBattleEvent); }, r => new(r.Int(), r.UShort(), r.List(ReadBattleEvent)));
        Register<BattleEnded>(PacketType.BattleEnded, (w, p) => { w.Int(p.BattleId); w.Enum(p.Outcome); w.Int(p.ExperienceGained); }, r => new(r.Int(), r.Enum<BattleOutcome>(), r.Int()));

        Register<TeamList>(PacketType.TeamList, (w, p) => w.List(p.Members, WriteTeamMember), r => new(r.List(ReadTeamMember)));
        Register<EquipCompanion>(PacketType.EquipCompanion, (w, p) => w.Byte(p.Slot), r => new(r.Byte()));
        Register<ReorderTeam>(PacketType.ReorderTeam, (w, p) => { w.Byte(p.FromSlot); w.Byte(p.ToSlot); }, r => new(r.Byte(), r.Byte()));
        Register<RenameCompanion>(PacketType.RenameCompanion, (w, p) => { w.Byte(p.Slot); w.String(p.Nickname); }, r => new(r.Byte(), r.String()));

        Register<EquipAccessory>(PacketType.EquipAccessory, (w, p) => { w.Enum(p.Slot); w.UShort(p.AccessoryId); }, r => new(r.Enum<AccessorySlot>(), r.UShort()));
        Register<AppearanceChanged>(PacketType.AppearanceChanged, (w, p) => { w.Int(p.NetworkId); WriteAppearance(w, p.Appearance); }, r => new(r.Int(), ReadAppearance(r)));

        Register<InteractNpc>(PacketType.InteractNpc, (w, p) => w.Int(p.NetworkId), r => new(r.Int()));
        Register<InteractObject>(PacketType.InteractObject, (w, p) => { w.Int(p.X); w.Int(p.Y); }, r => new(r.Int(), r.Int()));
        Register<DialogueShown>(PacketType.DialogueShown, (w, p) => { w.String(p.Speaker); w.String(p.Text); }, r => new(r.String(), r.String()));

        Register<BagChanged>(PacketType.BagChanged, (w, p) => w.List(p.Items, WriteBagItem), r => new(r.List(ReadBagItem)));
        Register<UseItem>(PacketType.UseItem, (w, p) => { w.UShort(p.ItemId); w.OptionalByte(p.TargetSlot); }, r => new(r.UShort(), r.OptionalByte()));

        Register<TradeRequest>(PacketType.TradeRequest, (w, p) => w.Int(p.TargetNetworkId), r => new(r.Int()));
        Register<TradeRequested>(PacketType.TradeRequested, (w, p) => { w.Int(p.TradeId); w.Int(p.FromNetworkId); w.String(p.FromName); }, r => new(r.Int(), r.Int(), r.String()));
        Register<TradeRespond>(PacketType.TradeRespond, (w, p) => { w.Int(p.TradeId); w.Bool(p.Accept); }, r => new(r.Int(), r.Bool()));
        Register<TradeOffer>(PacketType.TradeOffer,
            (w, p) => { w.Int(p.TradeId); w.List(p.CompanionSlots, (lw, slot) => lw.Byte(slot)); w.List(p.Items, WriteBagItem); w.Int(p.Money); },
            r => new(r.Int(), r.List(lr => lr.Byte()), r.List(ReadBagItem), r.Int()));
        Register<TradeOfferUpdated>(PacketType.TradeOfferUpdated,
            (w, p) => { w.Int(p.TradeId); w.Int(p.OwnerNetworkId); w.List(p.Companions, WriteTradeCompanion); w.List(p.Items, WriteBagItem); w.Int(p.Money); },
            r => new(r.Int(), r.Int(), r.List(ReadTradeCompanion), r.List(ReadBagItem), r.Int()));
        Register<TradeConfirm>(PacketType.TradeConfirm, (w, p) => w.Int(p.TradeId), r => new(r.Int()));
        Register<TradeConfirmed>(PacketType.TradeConfirmed, (w, p) => { w.Int(p.TradeId); w.Int(p.NetworkId); }, r => new(r.Int(), r.Int()));
        Register<TradeCancel>(PacketType.TradeCancel, (w, p) => w.Int(p.TradeId), r => new(r.Int()));
        Register<TradeCancelled>(PacketType.TradeCancelled, (w, p) => { w.Int(p.TradeId); w.String(p.Message); }, r => new(r.Int(), r.String()));
        Register<TradeCompleted>(PacketType.TradeCompleted, (w, p) => w.Int(p.TradeId), r => new(r.Int()));

        Register<ChatSend>(PacketType.ChatSend, (w, p) => w.String(p.Text), r => new(r.String()));
        Register<ChatMessage>(PacketType.ChatMessage, (w, p) => { w.Int(p.FromNetworkId); w.String(p.FromName); w.String(p.Text); }, r => new(r.Int(), r.String(), r.String()));
        Register<BattleChallenge>(PacketType.BattleChallenge, (w, p) => w.Int(p.TargetNetworkId), r => new(r.Int()));
        Register<BattleChallenged>(PacketType.BattleChallenged, (w, p) => { w.Int(p.ChallengeId); w.Int(p.FromNetworkId); w.String(p.FromName); }, r => new(r.Int(), r.Int(), r.String()));
        Register<BattleChallengeRespond>(PacketType.BattleChallengeRespond, (w, p) => { w.Int(p.ChallengeId); w.Bool(p.Accept); }, r => new(r.Int(), r.Bool()));
        Register<SocialEvent>(PacketType.SocialEvent, (w, p) => { w.Enum(p.EventType); w.Int(p.NetworkId); w.String(p.Name); }, r => new(r.Enum<SocialEventType>(), r.Int(), r.String()));
    }

    public static bool Supports(PacketType type) => Codecs.ContainsKey(type);

    public static void Write(NetDataWriter writer, IPacket packet)
    {
        if (!Codecs.TryGetValue(packet.Type, out var codec))
            throw new ArgumentOutOfRangeException(nameof(packet), packet.Type, "Packet type has no serializer.");

        var start = writer.Length;
        writer.Put((byte)packet.Type);
        codec.Write(new PacketWriter(writer), packet);

        var size = writer.Length - start;
        if (size > Protocol.MaxPacketBytes)
            throw new ArgumentException($"{packet.Type} is {size} bytes, above the limit of {Protocol.MaxPacketBytes}.", nameof(packet));
    }

    public static byte[] ToBytes(IPacket packet)
    {
        var writer = new NetDataWriter();
        Write(writer, packet);
        return writer.CopyData();
    }

    public static PacketReadResult Read(NetDataReader reader)
    {
        var size = reader.AvailableBytes;
        if (size == 0)
            return PacketReadResult.Fail(PacketError.Empty, size);

        if (size > Protocol.MaxPacketBytes)
            return PacketReadResult.Fail(PacketError.TooLarge, size);

        var type = (PacketType)reader.GetByte();
        if (!Codecs.TryGetValue(type, out var codec))
            return PacketReadResult.Fail(PacketError.UnknownType, size);

        try
        {
            var packet = codec.Read(new PacketReader(reader));
            return reader.AvailableBytes == 0
                ? PacketReadResult.Ok(packet, size)
                : PacketReadResult.Fail(PacketError.Malformed, size);
        }
        catch (PacketFormatException)
        {
            return PacketReadResult.Fail(PacketError.Malformed, size);
        }
    }

    public static PacketReadResult Read(byte[] data) => Read(new NetDataReader(data));

    private static void Register<T>(PacketType type, Action<PacketWriter, T> write, Func<PacketReader, T> read) where T : IPacket =>
        Codecs.Add(type, new Codec((writer, packet) => write(writer, (T)packet), reader => read(reader)));

    private static void WriteEntityState(PacketWriter w, EntityState s) { w.Int(s.NetworkId); w.Int(s.X); w.Int(s.Y); w.Enum(s.Facing); }
    private static EntityState ReadEntityState(PacketReader r) => new(r.Int(), r.Int(), r.Int(), r.Enum<Direction>());

    private static void WriteAppearance(PacketWriter w, Appearance a) { w.UShort(a.Body); w.UShort(a.Hair); w.UShort(a.Hat); w.UShort(a.Face); w.UShort(a.Top); w.UShort(a.Bottom); w.UShort(a.Shoes); w.UShort(a.Back); }
    private static Appearance ReadAppearance(PacketReader r) => new(r.UShort(), r.UShort(), r.UShort(), r.UShort(), r.UShort(), r.UShort(), r.UShort(), r.UShort());

    private static void WriteBattleCompanion(PacketWriter w, BattleCompanion c) { w.UShort(c.SpeciesId); w.String(c.Name); w.Byte(c.Level); w.Int(c.Hp); w.Int(c.MaxHp); }
    private static BattleCompanion ReadBattleCompanion(PacketReader r) => new(r.UShort(), r.String(), r.Byte(), r.Int(), r.Int());

    private static void WriteBattleEvent(PacketWriter w, BattleEvent e) { w.Enum(e.Actor); w.Enum(e.Action); w.Byte(e.Argument); w.Bool(e.Succeeded); w.Int(e.PlayerHp); w.Int(e.OpponentHp); }
    private static BattleEvent ReadBattleEvent(PacketReader r) => new(r.Enum<BattleSide>(), r.Enum<BattleActionType>(), r.Byte(), r.Bool(), r.Int(), r.Int());

    private static void WriteTeamMember(PacketWriter w, TeamMember m) { w.Byte(m.Slot); w.UShort(m.SpeciesId); w.String(m.Nickname); w.Byte(m.Level); w.Int(m.Hp); w.Int(m.MaxHp); w.Bool(m.IsEquipped); }
    private static TeamMember ReadTeamMember(PacketReader r) => new(r.Byte(), r.UShort(), r.String(), r.Byte(), r.Int(), r.Int(), r.Bool());

    private static void WriteBagItem(PacketWriter w, BagItem i) { w.UShort(i.ItemId); w.Int(i.Quantity); }
    private static BagItem ReadBagItem(PacketReader r) => new(r.UShort(), r.Int());

    private static void WriteTradeCompanion(PacketWriter w, TradeCompanion c) { w.UShort(c.SpeciesId); w.String(c.Nickname); w.Byte(c.Level); }
    private static TradeCompanion ReadTradeCompanion(PacketReader r) => new(r.UShort(), r.String(), r.Byte());
}

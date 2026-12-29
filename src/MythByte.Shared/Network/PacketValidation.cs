using MythByte.Shared.Network.Packets;
using MythByte.Shared.Validation;

namespace MythByte.Shared.Network;

public static class PacketValidation
{
    public static void Validate(this IPacket packet)
    {
        switch (packet)
        {
            case Authenticate p:
                p.Validate();
                break;
            case AuthenticateResult p:
                p.Validate();
                break;
            case PlayerInput p:
                p.Validate();
                break;
            case PlayerMoved p:
                p.Validate();
                break;
            case PlayerState p:
                p.Validate();
                break;
            case EquippedCompanionChanged p:
                p.Validate();
                break;
            case ChunkData p:
                p.Validate();
                break;
            case WorldSnapshot p:
                p.Validate();
                break;
            case EntitySpawned p:
                p.Validate();
                break;
            case EntityUpdated p:
                p.Validate();
                break;
            case EntityDespawned p:
                p.Validate();
                break;
            case WildEncounterStarted p:
                p.Validate();
                break;
            case BattleStarted p:
                p.Validate();
                break;
            case ChooseBattleAction p:
                p.Validate();
                break;
            case BattleTurnResult p:
                p.Validate();
                break;
            case BattleEnded p:
                p.Validate();
                break;
            case TeamList p:
                p.Validate();
                break;
            case EquipCompanion p:
                p.Validate();
                break;
            case ReorderTeam p:
                p.Validate();
                break;
            case RenameCompanion p:
                p.Validate();
                break;
            case EquipAccessory p:
                p.Validate();
                break;
            case AppearanceChanged p:
                p.Validate();
                break;
            case InteractNpc p:
                p.Validate();
                break;
            case InteractObject p:
                p.Validate();
                break;
            case DialogueShown p:
                p.Validate();
                break;
            case BagChanged p:
                p.Validate();
                break;
            case UseItem p:
                p.Validate();
                break;
            case TradeRequest p:
                p.Validate();
                break;
            case TradeRequested p:
                p.Validate();
                break;
            case TradeRespond p:
                p.Validate();
                break;
            case TradeOffer p:
                p.Validate();
                break;
            case TradeOfferUpdated p:
                p.Validate();
                break;
            case TradeConfirm p:
                p.Validate();
                break;
            case TradeConfirmed p:
                p.Validate();
                break;
            case TradeCancel p:
                p.Validate();
                break;
            case TradeCancelled p:
                p.Validate();
                break;
            case TradeCompleted p:
                p.Validate();
                break;
            case ChatSend p:
                p.Validate();
                break;
            case ChatMessage p:
                p.Validate();
                break;
            case BattleChallenge p:
                p.Validate();
                break;
            case BattleChallenged p:
                p.Validate();
                break;
            case BattleChallengeRespond p:
                p.Validate();
                break;
            case SocialEvent p:
                p.Validate();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(packet), packet.Type, "Packet type has no validation.");
        }
    }

    public static void Validate(this Authenticate packet) => Text(packet.Ticket, nameof(packet.Ticket), 1, Protocol.TicketMaxLength);

    public static void Validate(this AuthenticateResult packet)
    {
        if (packet.Succeeded)
            NetworkId(packet.NetworkId, nameof(packet.NetworkId));
        Text(packet.Message, nameof(packet.Message), 0, Protocol.MessageMaxLength);
    }

    public static void Validate(this PlayerInput packet) => Defined(packet.Direction, nameof(packet.Direction));

    public static void Validate(this PlayerMoved packet) => Defined(packet.Facing, nameof(packet.Facing));

    public static void Validate(this PlayerState packet)
    {
        NetworkId(packet.NetworkId, nameof(packet.NetworkId));
        Text(packet.Name, nameof(packet.Name), FieldLimits.CharacterNameMinLength, FieldLimits.CharacterNameMaxLength);
        Defined(packet.Facing, nameof(packet.Facing));
        Validate(packet.Appearance);
    }

    public static void Validate(this EquippedCompanionChanged packet) => NetworkId(packet.NetworkId, nameof(packet.NetworkId));

    public static void Validate(this ChunkData packet) => Text(packet.MapHash, nameof(packet.MapHash), 1, Protocol.MapHashMaxLength);

    public static void Validate(this WorldSnapshot packet)
    {
        Count(packet.Entities, nameof(packet.Entities), Protocol.MaxSnapshotEntities);
        foreach (var entity in packet.Entities)
            Validate(entity);
    }

    public static void Validate(this EntitySpawned packet)
    {
        NetworkId(packet.NetworkId, nameof(packet.NetworkId));
        Defined(packet.Kind, nameof(packet.Kind));
        Positive(packet.OwnerNetworkId, nameof(packet.OwnerNetworkId), allowZero: true);
        Text(packet.Name, nameof(packet.Name), 0, FieldLimits.CharacterNameMaxLength);
        Defined(packet.Facing, nameof(packet.Facing));
        if (packet.Kind == EntityKind.Player && packet.Appearance is null)
            throw new ArgumentException("A player needs an appearance.", nameof(packet.Appearance));
        if (packet.Appearance is not null)
            Validate(packet.Appearance);
    }

    public static void Validate(this EntityUpdated packet) => Validate(packet.State);

    public static void Validate(this EntityDespawned packet) => NetworkId(packet.NetworkId, nameof(packet.NetworkId));

    public static void Validate(this WildEncounterStarted packet)
    {
        NetworkId(packet.BattleId, nameof(packet.BattleId));
        ContentId(packet.SpeciesId, nameof(packet.SpeciesId));
        Level(packet.Level, nameof(packet.Level));
    }

    public static void Validate(this BattleStarted packet)
    {
        NetworkId(packet.BattleId, nameof(packet.BattleId));
        if (!packet.IsWild)
            NetworkId(packet.OpponentNetworkId, nameof(packet.OpponentNetworkId));
        Validate(packet.Player);
        Validate(packet.Opponent);
    }

    public static void Validate(this ChooseBattleAction packet)
    {
        NetworkId(packet.BattleId, nameof(packet.BattleId));
        Defined(packet.Action, nameof(packet.Action));
    }

    public static void Validate(this BattleTurnResult packet)
    {
        NetworkId(packet.BattleId, nameof(packet.BattleId));
        Count(packet.Events, nameof(packet.Events), Protocol.MaxBattleEvents);
        foreach (var battleEvent in packet.Events)
        {
            Defined(battleEvent.Actor, nameof(battleEvent.Actor));
            Defined(battleEvent.Action, nameof(battleEvent.Action));
            Positive(battleEvent.PlayerHp, nameof(battleEvent.PlayerHp), allowZero: true);
            Positive(battleEvent.OpponentHp, nameof(battleEvent.OpponentHp), allowZero: true);
        }
    }

    public static void Validate(this BattleEnded packet)
    {
        NetworkId(packet.BattleId, nameof(packet.BattleId));
        Defined(packet.Outcome, nameof(packet.Outcome));
        Positive(packet.ExperienceGained, nameof(packet.ExperienceGained), allowZero: true);
    }

    public static void Validate(this TeamList packet)
    {
        Count(packet.Members, nameof(packet.Members), Protocol.MaxTeamMembers);
        Distinct(packet.Members.Select(member => member.Slot), nameof(packet.Members));
        if (packet.Members.Count(member => member.IsEquipped) > 1)
            throw new ArgumentException("Only one companion can be equipped.", nameof(packet.Members));

        foreach (var member in packet.Members)
        {
            Slot(member.Slot, nameof(member.Slot));
            ContentId(member.SpeciesId, nameof(member.SpeciesId));
            Text(member.Nickname, nameof(member.Nickname), 0, FieldLimits.CompanionNicknameMaxLength);
            Level(member.Level, nameof(member.Level));
            Health(member.Hp, member.MaxHp, nameof(member.Hp));
        }
    }

    public static void Validate(this EquipCompanion packet) => Slot(packet.Slot, nameof(packet.Slot));

    public static void Validate(this ReorderTeam packet)
    {
        Slot(packet.FromSlot, nameof(packet.FromSlot));
        Slot(packet.ToSlot, nameof(packet.ToSlot));
        if (packet.FromSlot == packet.ToSlot)
            throw new ArgumentException("A companion cannot move to its own slot.", nameof(packet.ToSlot));
    }

    public static void Validate(this RenameCompanion packet)
    {
        Slot(packet.Slot, nameof(packet.Slot));
        Text(packet.Nickname, nameof(packet.Nickname), 0, FieldLimits.CompanionNicknameMaxLength);
        if (packet.Nickname.Length > 0 && string.IsNullOrWhiteSpace(packet.Nickname))
            throw new ArgumentException("A nickname cannot be only spaces.", nameof(packet.Nickname));
    }

    public static void Validate(this EquipAccessory packet)
    {
        Defined(packet.Slot, nameof(packet.Slot));
        if (packet.Slot == AccessorySlot.Body)
            ContentId(packet.AccessoryId, nameof(packet.AccessoryId));
    }

    public static void Validate(this AppearanceChanged packet)
    {
        NetworkId(packet.NetworkId, nameof(packet.NetworkId));
        Validate(packet.Appearance);
    }

    public static void Validate(this InteractNpc packet) => NetworkId(packet.NetworkId, nameof(packet.NetworkId));

    public static void Validate(this InteractObject packet)
    {
        Positive(packet.X, nameof(packet.X), allowZero: true);
        Positive(packet.Y, nameof(packet.Y), allowZero: true);
    }

    public static void Validate(this DialogueShown packet)
    {
        Text(packet.Speaker, nameof(packet.Speaker), 0, FieldLimits.CharacterNameMaxLength);
        Text(packet.Text, nameof(packet.Text), 1, Protocol.DialogueMaxLength);
    }

    public static void Validate(this BagChanged packet)
    {
        Count(packet.Items, nameof(packet.Items), Protocol.MaxBagItems);
        Items(packet.Items, nameof(packet.Items), allowZero: true);
    }

    public static void Validate(this UseItem packet)
    {
        ContentId(packet.ItemId, nameof(packet.ItemId));
        if (packet.TargetSlot is { } slot)
            Slot(slot, nameof(packet.TargetSlot));
    }

    public static void Validate(this TradeRequest packet) => NetworkId(packet.TargetNetworkId, nameof(packet.TargetNetworkId));

    public static void Validate(this TradeRequested packet)
    {
        NetworkId(packet.TradeId, nameof(packet.TradeId));
        NetworkId(packet.FromNetworkId, nameof(packet.FromNetworkId));
        Text(packet.FromName, nameof(packet.FromName), FieldLimits.CharacterNameMinLength, FieldLimits.CharacterNameMaxLength);
    }

    public static void Validate(this TradeRespond packet) => NetworkId(packet.TradeId, nameof(packet.TradeId));

    public static void Validate(this TradeOffer packet)
    {
        NetworkId(packet.TradeId, nameof(packet.TradeId));
        Count(packet.CompanionSlots, nameof(packet.CompanionSlots), Protocol.MaxTradeCompanions);
        Distinct(packet.CompanionSlots, nameof(packet.CompanionSlots));
        foreach (var slot in packet.CompanionSlots)
            Slot(slot, nameof(packet.CompanionSlots));
        Count(packet.Items, nameof(packet.Items), Protocol.MaxTradeItems);
        Items(packet.Items, nameof(packet.Items), allowZero: false);
        Positive(packet.Money, nameof(packet.Money), allowZero: true);
    }

    public static void Validate(this TradeOfferUpdated packet)
    {
        NetworkId(packet.TradeId, nameof(packet.TradeId));
        NetworkId(packet.OwnerNetworkId, nameof(packet.OwnerNetworkId));
        Count(packet.Companions, nameof(packet.Companions), Protocol.MaxTradeCompanions);
        foreach (var companion in packet.Companions)
        {
            ContentId(companion.SpeciesId, nameof(companion.SpeciesId));
            Text(companion.Nickname, nameof(companion.Nickname), 0, FieldLimits.CompanionNicknameMaxLength);
            Level(companion.Level, nameof(companion.Level));
        }
        Count(packet.Items, nameof(packet.Items), Protocol.MaxTradeItems);
        Items(packet.Items, nameof(packet.Items), allowZero: false);
        Positive(packet.Money, nameof(packet.Money), allowZero: true);
    }

    public static void Validate(this TradeConfirm packet) => NetworkId(packet.TradeId, nameof(packet.TradeId));

    public static void Validate(this TradeConfirmed packet)
    {
        NetworkId(packet.TradeId, nameof(packet.TradeId));
        NetworkId(packet.NetworkId, nameof(packet.NetworkId));
    }

    public static void Validate(this TradeCancel packet) => NetworkId(packet.TradeId, nameof(packet.TradeId));

    public static void Validate(this TradeCancelled packet)
    {
        NetworkId(packet.TradeId, nameof(packet.TradeId));
        Text(packet.Message, nameof(packet.Message), 0, Protocol.MessageMaxLength);
    }

    public static void Validate(this TradeCompleted packet) => NetworkId(packet.TradeId, nameof(packet.TradeId));

    public static void Validate(this ChatSend packet)
    {
        Text(packet.Text, nameof(packet.Text), 1, FieldLimits.ChatMessageMaxLength);
        if (string.IsNullOrWhiteSpace(packet.Text))
            throw new ArgumentException("A chat message cannot be empty.", nameof(packet.Text));
    }

    public static void Validate(this ChatMessage packet)
    {
        NetworkId(packet.FromNetworkId, nameof(packet.FromNetworkId));
        Text(packet.FromName, nameof(packet.FromName), FieldLimits.CharacterNameMinLength, FieldLimits.CharacterNameMaxLength);
        Text(packet.Text, nameof(packet.Text), 1, FieldLimits.ChatMessageMaxLength);
    }

    public static void Validate(this BattleChallenge packet) => NetworkId(packet.TargetNetworkId, nameof(packet.TargetNetworkId));

    public static void Validate(this BattleChallenged packet)
    {
        NetworkId(packet.ChallengeId, nameof(packet.ChallengeId));
        NetworkId(packet.FromNetworkId, nameof(packet.FromNetworkId));
        Text(packet.FromName, nameof(packet.FromName), FieldLimits.CharacterNameMinLength, FieldLimits.CharacterNameMaxLength);
    }

    public static void Validate(this BattleChallengeRespond packet) => NetworkId(packet.ChallengeId, nameof(packet.ChallengeId));

    public static void Validate(this SocialEvent packet)
    {
        Defined(packet.EventType, nameof(packet.EventType));
        NetworkId(packet.NetworkId, nameof(packet.NetworkId));
        Text(packet.Name, nameof(packet.Name), 1, FieldLimits.CharacterNameMaxLength);
    }

    private static void Validate(EntityState state)
    {
        NetworkId(state.NetworkId, nameof(state.NetworkId));
        Defined(state.Facing, nameof(state.Facing));
    }

    private static void Validate(Appearance appearance) => ContentId(appearance.Body, nameof(appearance.Body));

    private static void Validate(BattleCompanion companion)
    {
        ContentId(companion.SpeciesId, nameof(companion.SpeciesId));
        Text(companion.Name, nameof(companion.Name), 1, FieldLimits.CompanionNicknameMaxLength);
        Level(companion.Level, nameof(companion.Level));
        Health(companion.Hp, companion.MaxHp, nameof(companion.Hp));
    }

    private static void Items(IReadOnlyList<BagItem> items, string name, bool allowZero)
    {
        Distinct(items.Select(item => item.ItemId), name);
        foreach (var item in items)
        {
            ContentId(item.ItemId, nameof(item.ItemId));
            Positive(item.Quantity, nameof(item.Quantity), allowZero);
        }
    }

    private static void Text(string? value, string name, int minLength, int maxLength)
    {
        if (value is null || value.Length < minLength || value.Length > maxLength)
            throw new ArgumentException($"{name} must be {minLength} to {maxLength} characters.", name);
    }

    private static void Defined<TEnum>(TEnum value, string name) where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new ArgumentException($"{name} has an unknown value.", name);
    }

    private static void NetworkId(int value, string name)
    {
        if (value <= 0)
            throw new ArgumentException($"{name} must be a positive id.", name);
    }

    private static void ContentId(ushort value, string name)
    {
        if (value == 0)
            throw new ArgumentException($"{name} is required.", name);
    }

    private static void Positive(int value, string name, bool allowZero)
    {
        if (value < 0 || (!allowZero && value == 0))
            throw new ArgumentException($"{name} must be {(allowZero ? "zero or more" : "more than zero")}.", name);
    }

    private static void Level(byte value, string name)
    {
        if (value == 0)
            throw new ArgumentException($"{name} must be at least 1.", name);
    }

    private static void Health(int hp, int maxHp, string name)
    {
        if (maxHp <= 0 || hp < 0 || hp > maxHp)
            throw new ArgumentException($"{name} must be between 0 and the maximum HP.", name);
    }

    private static void Slot(byte slot, string name)
    {
        if (slot >= Protocol.MaxTeamMembers)
            throw new ArgumentException($"{name} must be below {Protocol.MaxTeamMembers}.", name);
    }

    private static void Count<T>(IReadOnlyList<T>? list, string name, int max)
    {
        if (list is null || list.Count > max)
            throw new ArgumentException($"{name} can hold at most {max} entries.", name);
    }

    private static void Distinct<T>(IEnumerable<T> values, string name)
    {
        var seen = new HashSet<T>();
        if (values.Any(value => !seen.Add(value)))
            throw new ArgumentException($"{name} contains duplicates.", name);
    }
}

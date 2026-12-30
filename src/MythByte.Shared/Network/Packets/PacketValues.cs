namespace MythByte.Shared.Network.Packets;

public sealed record EntityState(int NetworkId, int X, int Y, Direction Facing);

public sealed record Appearance(ushort Body, ushort Hair, ushort Hat, ushort Face, ushort Top, ushort Bottom, ushort Shoes, ushort Back);

public sealed record BattleCompanion(ushort SpeciesId, string Name, byte Level, int Hp, int MaxHp);

public sealed record BattleEvent(BattleSide Actor, BattleActionType Action, byte Argument, bool Succeeded, int PlayerHp, int OpponentHp);

public sealed record TeamMember(byte Slot, ushort SpeciesId, string Nickname, byte Level, int Hp, int MaxHp, bool IsEquipped);

public sealed record BagItem(ushort ItemId, int Quantity);

public sealed record TradeCompanion(ushort SpeciesId, string Nickname, byte Level);

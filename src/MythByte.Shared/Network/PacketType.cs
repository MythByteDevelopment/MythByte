namespace MythByte.Shared.Network;

public enum PacketType : byte
{
    Authenticate = 1,
    AuthenticateResult = 2,

    PlayerInput = 10,
    PlayerMoved = 11,
    PlayerState = 12,
    EquippedCompanionChanged = 13,

    ChunkData = 20,
    WorldSnapshot = 21,

    EntitySpawned = 30,
    EntityUpdated = 31,
    EntityDespawned = 32,

    WildEncounterStarted = 40,

    BattleStarted = 50,
    ChooseBattleAction = 51,
    BattleTurnResult = 52,
    BattleEnded = 53,

    TeamList = 60,
    EquipCompanion = 61,
    ReorderTeam = 62,
    RenameCompanion = 63,

    EquipAccessory = 70,
    AppearanceChanged = 71,

    InteractNpc = 80,
    InteractObject = 81,
    DialogueShown = 82,

    BagChanged = 90,
    UseItem = 91,

    TradeRequest = 100,
    TradeRequested = 101,
    TradeRespond = 102,
    TradeOffer = 103,
    TradeOfferUpdated = 104,
    TradeConfirm = 105,
    TradeConfirmed = 106,
    TradeCancel = 107,
    TradeCancelled = 108,
    TradeCompleted = 109,

    ChatSend = 110,
    ChatMessage = 111,
    BattleChallenge = 112,
    BattleChallenged = 113,
    BattleChallengeRespond = 114,
    SocialEvent = 115
}

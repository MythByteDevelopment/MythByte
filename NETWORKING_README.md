# Networking

MythByte uses UDP with [LiteNetLib](https://github.com/RevenantX/LiteNetLib). The game server listens on port 7780; all values come from `GameServerOptions`.

## Protocol version
`Protocol.Version` in `MythByte.Shared.Network` is the protocol version (currently `3`). Raise it whenever a packet changes. The client and server must also have the same app version (`AppVersion`), so a client from another release is always rejected.

## Connect handshake
The client sends its connect data inside LiteNetLib's connection request; the server answers by accepting or rejecting it. Strings are LiteNetLib strings (UTF-8 with a length prefix).

**ConnectRequest** (client to server)

| Field | Type | Limit |
|---|---|---|
| ProtocolVersion | int | must equal `Protocol.Version` |
| ClientVersion | string | 1 to 32 characters, must equal the server version |

**ConnectRejected** (server to client, as reject or disconnect data)

| Field | Type | Values |
|---|---|---|
| Reason | byte | 1 InvalidRequest, 2 OutdatedClient, 3 ServerFull, 4 ServerShutdown, 5 TooManyPackets |
| Message | string | Up to 200 characters, shown to the player |

The server checks in this order:

| Check | Result |
|---|---|
| Missing or malformed data | InvalidRequest, "Invalid connect request." |
| Other protocol or client version | OutdatedClient, "Update your client to vX.Y.Z." |
| Players (connected plus pending) at `MaxPlayers` | ServerFull, "The server is full (N players). Try again later." |

When the server stops, every connected client gets a ServerShutdown message.

## Connections
- Each accepted player gets a small network id (the lowest free number from 1). Database Guids never go over the wire.
- A client that stops answering is removed after `DisconnectTimeoutMilliseconds`.
- LiteNetLib events are only handled when the simulation loop polls, so connection state is only touched on the simulation thread.

## Packet format
Every game packet is one LiteNetLib message: a `PacketType` byte followed by the fields of that packet in order. Contracts (records implementing `IPacket`) and `PacketType` live in `MythByte.Shared.Network`; `PacketSerializer` in `MythByte.Networking.Packets` reads and writes them.

| Type | Encoding |
|---|---|
| bool, byte, enum | 1 byte (enums are written as their byte value) |
| ushort | 2 bytes, little endian |
| int, uint | 4 bytes, little endian |
| string | LiteNetLib string: ushort length, then UTF-8 bytes |
| optional | bool "present", then the value |
| list | ushort count, then the entries |

Ids on the wire are never database Guids: players, entities, battles, trades and challenges use small server-assigned `int` ids, content (species, items, accessories, maps) uses `ushort` content ids where 0 means none.

### Size limits and reading
- A packet may be at most `Protocol.MaxPacketBytes` (2048) bytes. Larger packets are dropped and logged with their size; the serializer refuses to write one.
- A packet is dropped and logged when it is empty, has an unknown type, ends too early, has a list or string longer than the packet, or has bytes left over.
- List limits: `MaxSnapshotEntities` 32, `MaxTeamMembers` 10, `MaxBagItems` 100, `MaxTradeCompanions` 10, `MaxTradeItems` 20, `MaxBattleEvents` 16. Text limits come from `FieldLimits` and `Protocol` (ticket 128, message 200, dialogue 500, map hash 64).
- Sequenced packets are not fragmented by LiteNetLib, so they must fit in one datagram; a full world snapshot does (tested). Send more than 32 entities as several snapshots.

### Validation
Every packet type has a `Validate()` extension in `PacketValidation` (Shared) that throws `ArgumentException` on the first problem: unknown enum values, ids that must be positive, required content ids, text lengths, list sizes, duplicate slots or items, HP within max HP, team slots below 10. `IPacket.Validate()` dispatches to the right one.

On the game server, `PacketHandlers.TryHandle` calls `Validate()` before every handler, so a handler only ever gets a valid packet. Register handlers with `IPacketHandlers.On<TPacket>((connection, packet) => ...)`. An invalid packet is dropped and logged; the player stays connected.

### Receiving on the game server
`PacketReceiver` handles every incoming packet on the simulation thread, in this order:

1. Ignore packets from peers that are not connected players.
2. Rate limit (see below).
3. Drop and log unreadable packets (too large, unknown type, malformed).
4. Drop and log packets that only the server may send (`PacketTypes.DirectionOf`).
5. Validate and pass to the handler; packets without a handler are dropped (debug log).

### Rate limits
Each connection may send `MaxPacketsPerSecond` packets per second (`GameServerOptions`, default 60). Above that, the rest of that second is dropped (throttled, logged once per second). After `ThrottledSecondsBeforeKick` throttled seconds in a row (default 3) the player is disconnected with `TooManyPackets`, "You were disconnected for sending too many packets." A second without throttling resets the count.

### Delivery
Movement is unreliable and sequenced (`PlayerInput`, `PlayerMoved`, `WorldSnapshot`, `EntityUpdated`). Everything else, including battles and trades, is reliable and ordered (`PacketDelivery.For`).

## Packets
C = client to server, S = server to client. Fields are written in the order shown.

| Category | Id | Packet | Dir | Fields |
|---|---|---|---|---|
| Connection | 1 | Authenticate | C | Ticket string |
| Connection | 2 | AuthenticateResult | S | Succeeded bool, NetworkId int, Message string |
| Player | 10 | PlayerInput | C | Sequence uint, Direction |
| Player | 11 | PlayerMoved | S | LastInputSequence uint, X int, Y int, Facing |
| Player | 12 | PlayerState | S | NetworkId int, Name string, MapId ushort, X int, Y int, Facing, Appearance |
| Player | 13 | EquippedCompanionChanged | S | NetworkId int, SpeciesId ushort (0 = none) |
| World | 20 | ChunkData | S | MapId ushort, ChunkX int, ChunkY int, MapHash string |
| World | 21 | WorldSnapshot | S | Tick uint, Entities list of EntityState |
| Entities | 30 | EntitySpawned | S | NetworkId int, Kind, OwnerNetworkId int (0 = none), ContentId ushort, Name string, MapId ushort, X int, Y int, Facing, optional Appearance (required for players) |
| Entities | 31 | EntityUpdated | S | EntityState |
| Entities | 32 | EntityDespawned | S | NetworkId int |
| Encounter | 40 | WildEncounterStarted | S | BattleId int, SpeciesId ushort, Level byte |
| Battle | 50 | BattleStarted | S | BattleId int, IsWild bool, OpponentNetworkId int, Player BattleCompanion, Opponent BattleCompanion |
| Battle | 51 | ChooseBattleAction | C | BattleId int, Turn ushort, Action, Argument byte (skill or team slot) |
| Battle | 52 | BattleTurnResult | S | BattleId int, Turn ushort, Events list of BattleEvent |
| Battle | 53 | BattleEnded | S | BattleId int, Outcome, ExperienceGained int |
| Team | 60 | TeamList | S | Members list of TeamMember |
| Team | 61 | EquipCompanion | C | Slot byte |
| Team | 62 | ReorderTeam | C | FromSlot byte, ToSlot byte |
| Team | 63 | RenameCompanion | C | Slot byte, Nickname string (empty = species name) |
| Appearance | 70 | EquipAccessory | C | Slot, AccessoryId ushort (0 = remove, not for Body) |
| Appearance | 71 | AppearanceChanged | S | NetworkId int, Appearance |
| Interaction | 80 | InteractNpc | C | NetworkId int |
| Interaction | 81 | InteractObject | C | X int, Y int |
| Interaction | 82 | DialogueShown | S | Speaker string, Text string |
| Inventory | 90 | BagChanged | S | Items list of BagItem (quantity 0 = removed) |
| Inventory | 91 | UseItem | C | ItemId ushort, optional TargetSlot byte |
| Trade | 100 | TradeRequest | C | TargetNetworkId int |
| Trade | 101 | TradeRequested | S | TradeId int, FromNetworkId int, FromName string |
| Trade | 102 | TradeRespond | C | TradeId int, Accept bool |
| Trade | 103 | TradeOffer | C | TradeId int, CompanionSlots list of byte, Items list of BagItem, Money int |
| Trade | 104 | TradeOfferUpdated | S | TradeId int, OwnerNetworkId int, Companions list of TradeCompanion, Items list of BagItem, Money int |
| Trade | 105 | TradeConfirm | C | TradeId int |
| Trade | 106 | TradeConfirmed | S | TradeId int, NetworkId int |
| Trade | 107 | TradeCancel | C | TradeId int |
| Trade | 108 | TradeCancelled | S | TradeId int, Message string |
| Trade | 109 | TradeCompleted | S | TradeId int |
| Social | 110 | ChatSend | C | Text string |
| Social | 111 | ChatMessage | S | FromNetworkId int, FromName string, Text string |
| Social | 112 | BattleChallenge | C | TargetNetworkId int |
| Social | 113 | BattleChallenged | S | ChallengeId int, FromNetworkId int, FromName string |
| Social | 114 | BattleChallengeRespond | C | ChallengeId int, Accept bool |
| Social | 115 | SocialEvent | S | EventType, NetworkId int, Name string |

Connect and disconnect are not game packets: they travel as LiteNetLib connect and disconnect data (`ConnectRequest`, `ConnectRejected`, see above).

### Shared values

| Value | Fields |
|---|---|
| EntityState | NetworkId int, X int, Y int, Facing |
| Appearance | Body, Hair, Hat, Face, Top, Bottom, Shoes, Back (ushort accessory ids, 0 = empty, Body required) |
| BattleCompanion | SpeciesId ushort, Name string, Level byte, Hp int, MaxHp int |
| BattleEvent | Actor, Action, Argument byte, Succeeded bool, PlayerHp int, OpponentHp int |
| TeamMember | Slot byte, SpeciesId ushort, Nickname string, Level byte, Hp int, MaxHp int, IsEquipped bool |
| BagItem | ItemId ushort, Quantity int |
| TradeCompanion | SpeciesId ushort, Nickname string, Level byte |

### Enums

| Enum | Values |
|---|---|
| Direction | 1 Down, 2 Up, 3 Left, 4 Right |
| EntityKind | 1 Player, 2 Companion, 3 Npc |
| BattleActionType | 1 Fight, 2 Catch, 3 Companion, 4 Run |
| BattleSide | 1 Player, 2 Opponent |
| BattleOutcome | 1 Won, 2 Lost, 3 Caught, 4 Fled, 5 OpponentFled |
| AccessorySlot | 1 Body, 2 Hair, 3 Hat, 4 Face, 5 Top, 6 Bottom, 7 Shoes, 8 Back |
| SocialEventType | 1 PartyInvite, 2 PartyJoined, 3 PartyLeft, 4 GuildInvite, 5 GuildJoined, 6 GuildLeft |

### Adding or changing a packet
1. Add the record in `MythByte.Shared/Network/Packets` and a `PacketType` value; add it to `PacketTypes` if the client sends it.
2. Add a `Validate()` extension in `PacketValidation` and a case in `Validate(this IPacket)`.
3. Register it in `PacketSerializer`; add it to `PacketDelivery` if it is movement.
4. Add a sample to `PacketSamples` in the unit tests (the tests fail until every type has one).
5. Raise `Protocol.Version` and update this file.


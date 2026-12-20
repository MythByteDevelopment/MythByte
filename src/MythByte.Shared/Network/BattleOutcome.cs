namespace MythByte.Shared.Network;

public enum BattleOutcome : byte
{
    Won = 1,
    Lost = 2,
    Caught = 3,
    Fled = 4,
    OpponentFled = 5
}

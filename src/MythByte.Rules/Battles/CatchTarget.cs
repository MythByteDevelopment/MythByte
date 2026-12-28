namespace MythByte.Rules.Battles;

public sealed record CatchTarget(double CatchRate, int CritterLevel, int? PlayerLevel = null);

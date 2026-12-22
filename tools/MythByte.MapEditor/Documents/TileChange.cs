namespace MythByte.MapEditor.Documents;

public readonly record struct TileChange(string Layer, int Index, int BeforeGid, uint BeforeFlip, int AfterGid);

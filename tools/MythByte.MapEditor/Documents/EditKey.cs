namespace MythByte.MapEditor.Documents;

public readonly record struct EditKey(EditKind Kind, int Id, string Name)
{
    public static EditKey Tile(string layer, int index) => new(EditKind.Tile, index, layer);

    public static EditKey Object(int id) => new(EditKind.Object, id, string.Empty);

    public static EditKey Property(string name) => new(EditKind.Property, 0, name);

    public override int GetHashCode() => (Id * 397) ^ ((int)Kind << 28) ^ (Name.Length == 0 ? 0 : (Name.Length * 31) + Name[0]);
}

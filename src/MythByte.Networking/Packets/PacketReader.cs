using LiteNetLib.Utils;

namespace MythByte.Networking.Packets;

public sealed class PacketReader(NetDataReader reader)
{
    public int Remaining => reader.AvailableBytes;

    public byte Byte() => reader.TryGetByte(out var value) ? value : throw Missing(nameof(Byte));
    public bool Bool() => reader.TryGetBool(out var value) ? value : throw Missing(nameof(Bool));
    public ushort UShort() => reader.TryGetUShort(out var value) ? value : throw Missing(nameof(UShort));
    public int Int() => reader.TryGetInt(out var value) ? value : throw Missing(nameof(Int));
    public uint UInt() => reader.TryGetUInt(out var value) ? value : throw Missing(nameof(UInt));
    public string String() => reader.TryGetString(out var value) && value is not null ? value : throw Missing(nameof(String));
    public TEnum Enum<TEnum>() where TEnum : struct, Enum => (TEnum)System.Enum.ToObject(typeof(TEnum), Byte());

    public byte? OptionalByte() => Bool() ? Byte() : null;

    public T? Optional<T>(Func<PacketReader, T> read) where T : class => Bool() ? read(this) : null;

    public IReadOnlyList<T> List<T>(Func<PacketReader, T> read)
    {
        var count = UShort();
        if (count > Remaining)
            throw new PacketFormatException($"List of {count} entries is longer than the packet.");

        var items = new List<T>(count);
        for (var i = 0; i < count; i++)
            items.Add(read(this));
        return items;
    }

    private static PacketFormatException Missing(string field) => new($"Packet ended while reading a {field}.");
}

using LiteNetLib.Utils;

namespace MythByte.Networking.Packets;

public sealed class PacketWriter(NetDataWriter writer)
{
    public void Byte(byte value) => writer.Put(value);
    public void Bool(bool value) => writer.Put(value);
    public void UShort(ushort value) => writer.Put(value);
    public void Int(int value) => writer.Put(value);
    public void UInt(uint value) => writer.Put(value);
    public void String(string value) => writer.Put(value);
    public void Enum<TEnum>(TEnum value) where TEnum : struct, Enum => writer.Put(Convert.ToByte(value));

    public void OptionalByte(byte? value)
    {
        writer.Put(value.HasValue);
        if (value.HasValue)
            writer.Put(value.Value);
    }

    public void Optional<T>(T? value, Action<PacketWriter, T> write) where T : class
    {
        writer.Put(value is not null);
        if (value is not null)
            write(this, value);
    }

    public void List<T>(IReadOnlyList<T> items, Action<PacketWriter, T> write)
    {
        writer.Put(checked((ushort)items.Count));
        foreach (var item in items)
            write(this, item);
    }
}

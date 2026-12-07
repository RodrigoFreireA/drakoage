namespace Drako.Protocol.Messages;

public readonly record struct InventorySlot(ushort ItemId, ushort Quantity);

public sealed record InventoryUpdateMessage(IReadOnlyList<InventorySlot> Slots) : IMessage
{
    public const int SlotCount = 20;
    public MessageType Type => MessageType.InventoryUpdate;

    public void WriteBody(BinaryWriter writer)
    {
        if (Slots.Count != SlotCount) throw new InvalidDataException("Inventário deve ter 20 espaços.");
        writer.Write((byte)Slots.Count);
        foreach (InventorySlot slot in Slots) { writer.Write(slot.ItemId); writer.Write(slot.Quantity); }
    }

    public static InventoryUpdateMessage Read(BinaryReader reader)
    {
        int count = reader.ReadByte();
        if (count != SlotCount) throw new InvalidDataException("Inventário deve ter 20 espaços.");
        var slots = new InventorySlot[count];
        for (int i = 0; i < count; i++) slots[i] = new InventorySlot(reader.ReadUInt16(), reader.ReadUInt16());
        return new InventoryUpdateMessage(slots);
    }
}

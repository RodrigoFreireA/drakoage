namespace Drako.Protocol.Messages;

public sealed record PickupLootMessage(int LootEntityId) : IMessage
{
    public MessageType Type => MessageType.PickupLoot;
    public void WriteBody(BinaryWriter writer) => writer.Write(LootEntityId);
    public static PickupLootMessage Read(BinaryReader reader) => new(reader.ReadInt32());
}

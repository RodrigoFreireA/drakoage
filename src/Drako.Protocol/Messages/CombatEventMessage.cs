namespace Drako.Protocol.Messages;

public sealed record CombatEventMessage(int AttackerId, int TargetId, ushort Damage, bool TargetDied) : IMessage
{
    public MessageType Type => MessageType.CombatEvent;
    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(AttackerId);
        writer.Write(TargetId);
        writer.Write(Damage);
        writer.Write(TargetDied);
    }
    public static CombatEventMessage Read(BinaryReader reader) => new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadUInt16(), reader.ReadBoolean());
}

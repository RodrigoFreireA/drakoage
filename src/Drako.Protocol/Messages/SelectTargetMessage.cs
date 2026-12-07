namespace Drako.Protocol.Messages;

public sealed record SelectTargetMessage(int TargetEntityId) : IMessage
{
    public MessageType Type => MessageType.SelectTarget;
    public void WriteBody(BinaryWriter writer) => writer.Write(TargetEntityId);
    public static SelectTargetMessage Read(BinaryReader reader) => new(reader.ReadInt32());
}

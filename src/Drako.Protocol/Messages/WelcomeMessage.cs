namespace Drako.Protocol.Messages;

/// <summary>Resposta do servidor ao Hello: diz ao cliente qual entidade ele controla.</summary>
public sealed record WelcomeMessage(int EntityId, uint ServerTick) : IMessage
{
    public MessageType Type => MessageType.Welcome;

    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(EntityId);
        writer.Write(ServerTick);
    }

    public static WelcomeMessage Read(BinaryReader reader)
    {
        int entityId = reader.ReadInt32();
        uint serverTick = reader.ReadUInt32();
        return new WelcomeMessage(entityId, serverTick);
    }
}

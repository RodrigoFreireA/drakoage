namespace Drako.Protocol.Messages;

/// <summary>Primeira mensagem do cliente após conectar: identifica o jogador.</summary>
public sealed record HelloMessage(ushort ProtocolVersion, string PlayerName) : IMessage
{
    public MessageType Type => MessageType.Hello;

    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(ProtocolVersion);
        writer.Write(PlayerName); // BinaryWriter grava o tamanho antes do texto UTF-8
    }

    public static HelloMessage Read(BinaryReader reader)
    {
        ushort protocolVersion = reader.ReadUInt16();
        string playerName = reader.ReadString();
        return new HelloMessage(protocolVersion, playerName);
    }
}

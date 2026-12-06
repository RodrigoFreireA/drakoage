namespace Drako.Protocol.Messages;

/// <summary>
/// Intenção de movimento do cliente. O servidor decide a posição real (autoritativo).
/// Sequence cresce a cada envio; o servidor ignora comandos mais antigos que o último recebido,
/// já que pacotes sem entrega garantida podem chegar fora de ordem.
/// </summary>
public sealed record InputCommandMessage(uint Sequence, float DirectionX, float DirectionY, float DirectionZ, float Yaw) : IMessage
{
    public MessageType Type => MessageType.InputCommand;

    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(Sequence);
        writer.Write(DirectionX);
        writer.Write(DirectionY);
        writer.Write(DirectionZ);
        writer.Write(Yaw);
    }

    public static InputCommandMessage Read(BinaryReader reader)
    {
        uint sequence = reader.ReadUInt32();
        float directionX = reader.ReadSingle();
        float directionY = reader.ReadSingle();
        float directionZ = reader.ReadSingle();
        float yaw = reader.ReadSingle();
        return new InputCommandMessage(sequence, directionX, directionY, directionZ, yaw);
    }
}

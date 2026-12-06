namespace Drako.Protocol;

/// <summary>
/// Converte mensagens em bytes e de volta. Formato de todo pacote:
/// [1 byte MessageType][corpo da mensagem]. Números em little-endian (padrão do BinaryWriter).
/// </summary>
public static class MessageSerializer
{
    public static byte[] Serialize(IMessage message)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write((byte)message.Type);
            message.WriteBody(writer);
        }
        return stream.ToArray();
    }

    /// <summary>
    /// Lê o byte de tipo e devolve um leitor posicionado no início do corpo.
    /// Depois, chame o Read da mensagem correspondente, por exemplo HelloMessage.Read(reader).
    /// </summary>
    public static BinaryReader OpenReader(byte[] packet, out MessageType type)
    {
        if (packet.Length == 0 || packet.Length > ProtocolInfo.MaxPacketBytes)
        {
            throw new InvalidDataException($"Pacote com tamanho inválido: {packet.Length} bytes.");
        }
        var reader = new BinaryReader(new MemoryStream(packet, writable: false));
        type = (MessageType)reader.ReadByte();
        return reader;
    }

    /// <summary>
    /// Chame depois do Read da mensagem. Bytes sobrando significam pacote malformado ou de outra versão;
    /// aceitar isso deixaria o formato ambíguo.
    /// </summary>
    public static void EnsureFullyRead(BinaryReader reader)
    {
        if (reader.BaseStream.Position != reader.BaseStream.Length)
        {
            long extraBytes = reader.BaseStream.Length - reader.BaseStream.Position;
            throw new InvalidDataException($"Pacote com {extraBytes} bytes sobrando após a mensagem.");
        }
    }

    /// <summary>
    /// true para os erros que um pacote malformado pode causar na leitura:
    /// fim inesperado ou tamanho de texto inválido (IOException), prefixo de tamanho corrompido (FormatException)
    /// e as validações do próprio protocolo (InvalidDataException).
    /// Qualquer outra exceção é bug nosso e deve aparecer.
    /// </summary>
    public static bool IsMalformedPacketError(Exception exception)
    {
        return exception is IOException or FormatException or InvalidDataException;
    }
}

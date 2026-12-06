namespace Drako.Protocol.Messages;

/// <summary>Primeira mensagem do cliente após conectar: identifica o jogador.</summary>
public sealed record HelloMessage(ushort ProtocolVersion, string AccountName, string Password) : IMessage
{
    /// <summary>Retorna o identificador desta mensagem de protocolo.</summary>
    public MessageType Type => MessageType.Hello;

    /// <summary>Escreve a versão do protocolo e as credenciais no fluxo binário.</summary>
    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(ProtocolVersion);
        writer.Write(AccountName);
        writer.Write(Password);
    }

    /// <summary>Lê e valida os limites de conta e senha enviados pelo cliente.</summary>
    public static HelloMessage Read(BinaryReader reader)
    {
        ushort protocolVersion = reader.ReadUInt16();
        string accountName = reader.ReadString();
        string password = reader.ReadString();
        if (accountName.Length is < ProtocolInfo.MinAccountNameLength or > ProtocolInfo.MaxAccountNameLength
            || password.Length is < ProtocolInfo.MinPasswordLength or > ProtocolInfo.MaxPasswordLength)
        {
            throw new InvalidDataException("Nome da conta ou senha fora dos limites.");
        }

        return new HelloMessage(protocolVersion, accountName, password);
    }
}

namespace Drako.Protocol.Messages;

/// <summary>Informa ao cliente o motivo pelo qual o servidor rejeitou o login.</summary>
public sealed record LoginRejectedMessage(string Reason) : IMessage
{
    /// <summary>Retorna o identificador desta mensagem de protocolo.</summary>
    public MessageType Type => MessageType.LoginRejected;

    /// <summary>Escreve o motivo da rejeição no fluxo binário.</summary>
    public void WriteBody(BinaryWriter writer)
    {
        writer.Write(Reason);
    }

    /// <summary>Lê uma rejeição de login do fluxo binário.</summary>
    public static LoginRejectedMessage Read(BinaryReader reader)
    {
        string reason = reader.ReadString();
        return new LoginRejectedMessage(reason);
    }
}

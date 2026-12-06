namespace Drako.Protocol;

/// <summary>Constantes compartilhadas entre servidor e cliente.</summary>
public static class ProtocolInfo
{
    /// <summary>Aumente sempre que o formato binário de alguma mensagem mudar.</summary>
    public const ushort Version = 1;

    /// <summary>Chave exigida na conexão UDP; filtra pacotes que não são do jogo.</summary>
    public const string ConnectionKey = "drakoage";

    public const int DefaultPort = 7777;

    /// <summary>
    /// Maior pacote aceito. Nenhuma mensagem atual passa disso (o Snapshot cheio tem 1007 bytes);
    /// pacotes maiores são descartados antes de qualquer cópia ou leitura.
    /// </summary>
    public const int MaxPacketBytes = 1200;
}

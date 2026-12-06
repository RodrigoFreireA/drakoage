namespace Drako.Server;

/// <summary>Define valores padrão e opções operacionais do servidor.</summary>
public static class ServerSettings
{
    /// <summary>Intervalo, em segundos, entre salvamentos automáticos.</summary>
    public const int AutoSaveIntervalSeconds = 30;

    /// <summary>Caminho do banco usado quando nenhum arquivo é informado.</summary>
    public const string DefaultDatabasePath = "drakoage.db";

    /// <summary>Habilita cadastro automático, opção destinada apenas ao desenvolvimento.</summary>
    public const bool AllowAutoRegister = true;
}

namespace Drako.Client;

/// <summary>Guarda o modo de execução e as credenciais lidas da linha de comando.</summary>
public sealed record CommandLineOptions(string Mode, string AccountName, string Password, string[] Positionals)
{
    /// <summary>Interpreta opções de conta, senha e argumentos posicionais.</summary>
    public static CommandLineOptions Parse(string[] args)
    {
        string account = "jogador";
        string password = "jogador123";
        List<string> positionals = new();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--conta" && i + 1 < args.Length)
            {
                account = args[++i];
            }
            else if (args[i] == "--senha" && i + 1 < args.Length)
            {
                password = args[++i];
            }
            else
            {
                positionals.Add(args[i]);
            }
        }
        string mode = positionals.Count > 0 ? positionals[0] : "janela";
        if (mode == "bot" && account == "jogador")
        {
            account = "bot";
            password = "bot12345";
        }

        return new CommandLineOptions(mode, account, password, positionals.ToArray());
    }
}

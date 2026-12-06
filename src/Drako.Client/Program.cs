using Drako.Client;

// Ponto de entrada do cliente de teste. Modos:
//   (sem argumentos)         abre a janela Raylib
//   bot [segundos] [perdaPercentual] [latenciaMs]  bot sem janela; padrões: 5 s, 0%, 0 ms
//   print [segundos] [arquivo]  abre a janela, salva um print após N segundos e fecha
//                               (arquivo = só o nome; o Raylib salva na pasta atual)
Console.OutputEncoding = System.Text.Encoding.UTF8; // acentos corretos também quando a saída vai para arquivo
CommandLineOptions options = CommandLineOptions.Parse(args);
string mode = options.Mode;

switch (mode)
{
    case "bot":
        double botSeconds = options.Positionals.Length > 1 ? double.Parse(options.Positionals[1], System.Globalization.CultureInfo.InvariantCulture) : 5.0;
        int packetLossPercent = options.Positionals.Length > 2 ? int.Parse(options.Positionals[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
        int latencyMs = options.Positionals.Length > 3 ? int.Parse(options.Positionals[3], System.Globalization.CultureInfo.InvariantCulture) : 0;
        return BotRunner.Run(botSeconds, packetLossPercent, latencyMs, options.AccountName, options.Password);
    case "print":
        double printSeconds = options.Positionals.Length > 1 ? double.Parse(options.Positionals[1], System.Globalization.CultureInfo.InvariantCulture) : 3.0;
        string printFile = options.Positionals.Length > 2 ? options.Positionals[2] : "drako-print.png";
        ClientWindow.Run(printSeconds, printFile, options.AccountName, options.Password);
        return 0;
    default:
        ClientWindow.Run(null, "", options.AccountName, options.Password);
        return 0;
}

using Drako.Client;

// Ponto de entrada do cliente de teste. Modos:
//   (sem argumentos)         abre a janela Raylib
//   bot [segundos] [perdaPercentual] [latenciaMs]  bot sem janela; padrões: 5 s, 0%, 0 ms
//   print [segundos] [arquivo]  abre a janela, salva um print após N segundos e fecha
//                               (arquivo = só o nome; o Raylib salva na pasta atual)
Console.OutputEncoding = System.Text.Encoding.UTF8; // acentos corretos também quando a saída vai para arquivo
string mode = args.Length > 0 ? args[0] : "janela";

switch (mode)
{
    case "bot":
        double botSeconds = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 5.0;
        int packetLossPercent = args.Length > 2 ? int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 0;
        int latencyMs = args.Length > 3 ? int.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 0;
        return BotRunner.Run(botSeconds, packetLossPercent, latencyMs);
    case "print":
        double printSeconds = args.Length > 1 ? double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 3.0;
        string printFile = args.Length > 2 ? args[2] : "drako-print.png";
        ClientWindow.Run(printSeconds, printFile);
        return 0;
    default:
        ClientWindow.Run(null, "");
        return 0;
}

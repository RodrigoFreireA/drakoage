namespace Drako.Protocol;

/// <summary>
/// Regra única de entrega de cada mensagem. Servidor e cliente usam esta classe
/// para escolher o modo de envio da biblioteca de rede.
/// </summary>
public static class MessageDelivery
{
    /// <summary>
    /// true = entrega garantida e em ordem (login, chat).
    /// false = pode se perder (movimento e snapshots: o próximo pacote já substitui o perdido).
    /// </summary>
    public static bool IsReliable(MessageType type)
    {
        switch (type)
        {
            case MessageType.Hello:
            case MessageType.Welcome:
            case MessageType.LoginRejected:
            case MessageType.SelectTarget:
            case MessageType.CombatEvent:
            case MessageType.PickupLoot:
            case MessageType.InventoryUpdate:
                return true;
            case MessageType.InputCommand:
            case MessageType.Snapshot:
                return false;
            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de mensagem sem regra de entrega.");
        }
    }
}

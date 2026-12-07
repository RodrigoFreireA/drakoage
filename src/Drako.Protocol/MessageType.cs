namespace Drako.Protocol;

/// <summary>
/// Primeiro byte de todo pacote. Diz qual mensagem vem a seguir.
/// Nunca mude o número de um valor existente: isso quebra clientes antigos.
/// </summary>
public enum MessageType : byte
{
    Hello = 1,        // cliente -> servidor, entrega garantida
    Welcome = 2,      // servidor -> cliente, entrega garantida
    InputCommand = 3, // cliente -> servidor, sem entrega garantida
    Snapshot = 4,     // servidor -> cliente, sem entrega garantida
    LoginRejected = 5,
    SelectTarget = 6, // cliente -> servidor, entrega garantida
    CombatEvent = 7,  // servidor -> cliente, entrega garantida
    PickupLoot = 8,    // cliente -> servidor, entrega garantida
    InventoryUpdate = 9, // servidor -> cliente, entrega garantida
}

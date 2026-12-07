using Drako.Protocol;
using Drako.Protocol.Messages;
using LiteNetLib;
using System.Diagnostics;

namespace Drako.Client.Network;

/// <summary>
/// Conexão do cliente com o servidor. Envia Hello ao conectar e InputCommand a cada tick;
/// guarda o id recebido no Welcome e o snapshot mais recente. Usado tanto pela janela quanto pelo bot.
/// </summary>
public sealed class GameClient
{
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _netManager;
    private readonly string _accountName;
    private readonly string _password;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly NetworkConditionSimulator? _outgoingSimulator;
    private readonly NetworkConditionSimulator? _incomingSimulator;
    private NetPeer? _serverPeer;
    private uint _nextInputSequence = 1;
    private readonly Queue<InputFrame> _recentInputs = new();

    public GameClient(string accountName, string password, NetworkSimulationSettings? simulationSettings = null)
    {
        _accountName = accountName;
        _password = password;
        NetworkSimulationSettings settings = simulationSettings ?? NetworkSimulationSettings.None;
        if (settings.IsEnabled)
        {
            _outgoingSimulator = new NetworkConditionSimulator(settings, Random.Shared);
            _incomingSimulator = new NetworkConditionSimulator(settings, Random.Shared);
        }
        _netManager = new NetManager(_listener);
        _listener.PeerConnectedEvent += OnConnected;
        _listener.PeerDisconnectedEvent += OnDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    /// <summary>Id da entidade que este cliente controla; null até chegar o Welcome.</summary>
    public int? MyEntityId { get; private set; }

    /// <summary>Último snapshot recebido; null até chegar o primeiro.</summary>
    public SnapshotMessage? LatestSnapshot { get; private set; }

    public int SnapshotsReceived { get; private set; }
    public string? LoginRejectionReason { get; private set; }
    public InventoryUpdateMessage? LatestInventoryUpdate { get; private set; }

    /// <summary>Disparado para cada snapshot mais novo que o anterior, dentro de PollNetwork.</summary>
    public event Action<SnapshotMessage>? SnapshotReceived;
    public event Action<CombatEventMessage>? CombatEventReceived;

    public bool IsConnected => _serverPeer != null;

    public void Connect(string host, int port)
    {
        _netManager.Start();
        _netManager.Connect(host, port, ProtocolInfo.ConnectionKey);
    }

    public void Disconnect() => _netManager.Stop();

    /// <summary>Processa pacotes recebidos. Chame a cada frame.</summary>
    public void PollNetwork()
    {
        _netManager.PollEvents();
        double nowSeconds = _clock.Elapsed.TotalSeconds;
        if (_incomingSimulator != null)
        {
            foreach (byte[] packet in _incomingSimulator.TakeDuePackets(nowSeconds))
            {
                HandlePacket(packet);
            }
        }
        if (_outgoingSimulator != null && _serverPeer != null)
        {
            foreach (byte[] packet in _outgoingSimulator.TakeDuePackets(nowSeconds))
            {
                _serverPeer.Send(packet, ToDeliveryMethod((MessageType)packet[0])); // byte 0 = tipo da mensagem
            }
        }
    }

    /// <summary>
    /// Envia a direção desejada (comprimento até 1) e o yaw. Retorna o número de sequência usado,
    /// ou null se ainda não entrou no jogo (nada foi enviado).
    /// </summary>
    public uint? SendInput(float directionX, float directionZ, float yaw)
    {
        if (_serverPeer == null || MyEntityId == null)
        {
            return null;
        }
        uint sequence = _nextInputSequence;
        _nextInputSequence++;
        _recentInputs.Enqueue(new InputFrame(sequence, directionX, 0f, directionZ, yaw));
        while (_recentInputs.Count > InputCommandMessage.MaxFrames)
        {
            _recentInputs.Dequeue();
        }
        Send(new InputCommandMessage(_recentInputs.ToArray()));
        return sequence;
    }

    public void SendSelectTarget(int targetEntityId) => Send(new SelectTargetMessage(targetEntityId));
    public void SendPickupLoot(int lootEntityId) => Send(new PickupLootMessage(lootEntityId));

    /// <summary>Estado da própria entidade no último snapshot, se ela estiver nele.</summary>
    public EntityState? FindMyState()
    {
        if (LatestSnapshot == null || MyEntityId == null)
        {
            return null;
        }
        foreach (EntityState state in LatestSnapshot.Entities)
        {
            if (state.EntityId == MyEntityId.Value)
            {
                return state;
            }
        }
        return null;
    }

    private void OnConnected(NetPeer peer)
    {
        _serverPeer = peer;
        Send(new HelloMessage(ProtocolInfo.Version, _accountName, _password));
    }

    private void OnDisconnected(NetPeer peer, DisconnectInfo info)
    {
        _serverPeer = null;
        MyEntityId = null;
        Console.WriteLine($"[rede] desconectado: {info.Reason}");

        // Login recusado: o servidor manda o LoginRejected dentro do próprio pacote de desconexão.
        if (info.AdditionalData != null && info.AdditionalData.AvailableBytes > 0)
        {
            HandlePacket(info.AdditionalData.GetRemainingBytes());
        }
    }

    private void OnNetworkReceive(NetPeer peer, NetPacketReader packetReader, byte channel, DeliveryMethod deliveryMethod)
    {
        if (packetReader.AvailableBytes > ProtocolInfo.MaxPacketBytes)
        {
            Console.WriteLine($"[rede] pacote grande demais do servidor ({packetReader.AvailableBytes} bytes), ignorado");
            packetReader.Recycle();
            return;
        }
        byte[] packet = packetReader.GetRemainingBytes();
        packetReader.Recycle();

        bool reliable = deliveryMethod is DeliveryMethod.ReliableOrdered or DeliveryMethod.ReliableUnordered or DeliveryMethod.ReliableSequenced;
        if (_incomingSimulator != null) // rede ruim simulada: o pacote só é tratado quando o atraso vencer
        {
            _incomingSimulator.Enqueue(packet, reliable, _clock.Elapsed.TotalSeconds);
            return;
        }
        HandlePacket(packet);
    }

    private void HandlePacket(byte[] packet)
    {
        try
        {
            using BinaryReader reader = MessageSerializer.OpenReader(packet, out MessageType type);
            switch (type)
            {
                case MessageType.Welcome:
                    WelcomeMessage welcome = WelcomeMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    MyEntityId = welcome.EntityId;
                    Console.WriteLine($"[rede] Welcome: entidade {welcome.EntityId}, tick do servidor {welcome.ServerTick}");
                    break;
                case MessageType.Snapshot:
                    SnapshotMessage snapshot = SnapshotMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    // Snapshots chegam sem garantia de ordem: descarta os mais velhos que o atual.
                    SnapshotsReceived++;
                    if (LatestSnapshot == null || snapshot.Tick > LatestSnapshot.Tick)
                    {
                        LatestSnapshot = snapshot;
                        SnapshotReceived?.Invoke(snapshot);
                    }
                    break;
                case MessageType.LoginRejected:
                    LoginRejectionReason = LoginRejectedMessage.Read(reader).Reason;
                    MessageSerializer.EnsureFullyRead(reader);
                    Console.WriteLine($"[login] rejeitado: {LoginRejectionReason}");
                    break;
                case MessageType.CombatEvent:
                    CombatEventMessage combatEvent = CombatEventMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    CombatEventReceived?.Invoke(combatEvent);
                    break;
                case MessageType.InventoryUpdate:
                    LatestInventoryUpdate = InventoryUpdateMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    break;
                default:
                    Console.WriteLine($"[rede] mensagem inesperada do servidor: {type}");
                    break;
            }
        }
        catch (Exception exception) when (MessageSerializer.IsMalformedPacketError(exception))
        {
            // Pacote corrompido: ignora este e segue com o próximo em vez de fechar o cliente.
            Console.WriteLine($"[rede] pacote inválido do servidor: {exception.Message}");
        }
    }

    private void Send(IMessage message)
    {
        if (_serverPeer == null)
        {
            return;
        }
        byte[] bytes = MessageSerializer.Serialize(message);
        if (_outgoingSimulator != null)
        {
            _outgoingSimulator.Enqueue(bytes, MessageDelivery.IsReliable(message.Type), _clock.Elapsed.TotalSeconds);
            return;
        }
        _serverPeer.Send(bytes, ToDeliveryMethod(message.Type));
    }

    /// <summary>Mesma tradução do servidor: a regra vem de MessageDelivery.</summary>
    private static DeliveryMethod ToDeliveryMethod(MessageType type)
    {
        return MessageDelivery.IsReliable(type) ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Sequenced;
    }
}

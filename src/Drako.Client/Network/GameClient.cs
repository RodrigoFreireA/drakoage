using Drako.Protocol;
using Drako.Protocol.Messages;
using LiteNetLib;

namespace Drako.Client.Network;

/// <summary>
/// Conexão do cliente com o servidor. Envia Hello ao conectar e InputCommand a cada tick;
/// guarda o id recebido no Welcome e o snapshot mais recente. Usado tanto pela janela quanto pelo bot.
/// </summary>
public sealed class GameClient
{
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _netManager;
    private readonly string _playerName;
    private NetPeer? _serverPeer;
    private uint _nextInputSequence = 1;

    public GameClient(string playerName)
    {
        _playerName = playerName;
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

    /// <summary>Disparado para cada snapshot mais novo que o anterior, dentro de PollNetwork.</summary>
    public event Action<SnapshotMessage>? SnapshotReceived;

    public bool IsConnected => _serverPeer != null;

    public void Connect(string host, int port)
    {
        _netManager.Start();
        _netManager.Connect(host, port, ProtocolInfo.ConnectionKey);
    }

    public void Disconnect() => _netManager.Stop();

    /// <summary>Processa pacotes recebidos. Chame a cada frame.</summary>
    public void PollNetwork() => _netManager.PollEvents();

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
        Send(new InputCommandMessage(sequence, directionX, 0f, directionZ, yaw));
        return sequence;
    }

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
        Send(new HelloMessage(ProtocolInfo.Version, _playerName));
    }

    private void OnDisconnected(NetPeer peer, DisconnectInfo info)
    {
        _serverPeer = null;
        MyEntityId = null;
        Console.WriteLine($"[rede] desconectado: {info.Reason}");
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
        // Mesma tradução do servidor: regra vem de MessageDelivery.
        DeliveryMethod method = MessageDelivery.IsReliable(message.Type) ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Sequenced;
        _serverPeer.Send(bytes, method);
    }
}

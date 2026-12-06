using Drako.Core.Ecs;
using Drako.Protocol;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game;
using LiteNetLib;

namespace Drako.Server.Network;

/// <summary>
/// Liga a rede UDP (LiteNetLib) à <see cref="GameSimulation"/>.
/// Recebe Hello e InputCommand, responde com Welcome e envia um Snapshot por tick a cada jogador.
/// Tudo roda na thread principal: a LiteNetLib só entrega eventos dentro de PollNetwork.
/// </summary>
public sealed class GameServer
{
    private readonly GameSimulation _simulation;
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _netManager;

    // Jogadores que já mandaram Hello e têm entidade no mundo.
    private readonly Dictionary<int, Entity> _entityByPeerId = new();
    private readonly Dictionary<int, NetPeer> _peerById = new();

    public GameServer(GameSimulation simulation)
    {
        _simulation = simulation;
        _netManager = new NetManager(_listener);

        _listener.ConnectionRequestEvent += request => request.AcceptIfKey(ProtocolInfo.ConnectionKey);
        _listener.PeerConnectedEvent += OnPeerConnected;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    public int PlayerCount => _entityByPeerId.Count;

    public void Start(int port)
    {
        if (!_netManager.Start(port))
        {
            throw new InvalidOperationException($"Não foi possível abrir a porta UDP {port}.");
        }
    }

    public void Stop() => _netManager.Stop();

    /// <summary>Processa pacotes recebidos. Chame com frequência (a cada volta do laço principal).</summary>
    public void PollNetwork() => _netManager.PollEvents();

    /// <summary>Envia a cada jogador as entidades perto dele. Chame uma vez por tick, depois de simular.</summary>
    public void SendSnapshots()
    {
        foreach (KeyValuePair<int, Entity> pair in _entityByPeerId)
        {
            SnapshotMessage snapshot = _simulation.BuildSnapshotFor(pair.Value);
            Send(_peerById[pair.Key], snapshot);
        }
    }

    private void OnPeerConnected(NetPeer peer)
    {
        // A entidade só é criada quando chega o Hello.
        _peerById[peer.Id] = peer;
        Console.WriteLine($"[rede] conexão {peer.Id} aberta");
    }

    private void OnPeerDisconnected(NetPeer peer, DisconnectInfo info)
    {
        if (_entityByPeerId.Remove(peer.Id, out Entity entity))
        {
            _simulation.RemoveEntity(entity);
        }
        _peerById.Remove(peer.Id);
        Console.WriteLine($"[rede] conexão {peer.Id} fechada ({info.Reason})");
    }

    private void OnNetworkReceive(NetPeer peer, NetPacketReader packetReader, byte channel, DeliveryMethod deliveryMethod)
    {
        if (packetReader.AvailableBytes > ProtocolInfo.MaxPacketBytes)
        {
            Console.WriteLine($"[rede] conexão {peer.Id} enviou pacote grande demais ({packetReader.AvailableBytes} bytes)");
            packetReader.Recycle();
            peer.Disconnect();
            return;
        }
        byte[] packet = packetReader.GetRemainingBytes();
        packetReader.Recycle();

        try
        {
            using BinaryReader reader = MessageSerializer.OpenReader(packet, out MessageType type);
            switch (type)
            {
                case MessageType.Hello:
                    HelloMessage hello = HelloMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    HandleHello(peer, hello);
                    break;
                case MessageType.InputCommand:
                    InputCommandMessage input = InputCommandMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    HandleInput(peer, input);
                    break;
                default:
                    Console.WriteLine($"[rede] conexão {peer.Id} enviou mensagem inesperada {type}");
                    break;
            }
        }
        catch (Exception exception) when (MessageSerializer.IsMalformedPacketError(exception))
        {
            // Pacote malformado: desconecta em vez de derrubar o servidor.
            Console.WriteLine($"[rede] pacote inválido da conexão {peer.Id}: {exception.Message}");
            peer.Disconnect();
        }
    }

    private void HandleHello(NetPeer peer, HelloMessage hello)
    {
        if (hello.ProtocolVersion != ProtocolInfo.Version)
        {
            Console.WriteLine($"[rede] conexão {peer.Id} usa protocolo {hello.ProtocolVersion}, esperado {ProtocolInfo.Version}");
            peer.Disconnect();
            return;
        }
        if (_entityByPeerId.ContainsKey(peer.Id))
        {
            return; // Hello repetido: ignora
        }

        string name = hello.PlayerName.Trim();
        if (name.Length > WorldSettings.MaxPlayerNameLength)
        {
            name = name.Substring(0, WorldSettings.MaxPlayerNameLength);
        }

        // Nasce perto do centro do mapa, com um pequeno deslocamento para os jogadores não se sobreporem.
        float center = WorldSettings.MapSizeMeters / 2f;
        float x = center + Random.Shared.NextSingle() * 20f - 10f;
        float z = center + Random.Shared.NextSingle() * 20f - 10f;
        Entity entity = _simulation.SpawnPlayer(peer.Id, name, x, z);
        _entityByPeerId[peer.Id] = entity;

        Send(peer, new WelcomeMessage(entity.Id, _simulation.CurrentTick));
        Console.WriteLine($"[jogo] '{name}' entrou como entidade {entity.Id}");
    }

    private void HandleInput(NetPeer peer, InputCommandMessage input)
    {
        if (_entityByPeerId.TryGetValue(peer.Id, out Entity entity))
        {
            _simulation.ApplyInput(entity, input);
        }
    }

    private static void Send(NetPeer peer, IMessage message)
    {
        byte[] bytes = MessageSerializer.Serialize(message);
        peer.Send(bytes, ToDeliveryMethod(message.Type));
    }

    /// <summary>
    /// Traduz a regra do protocolo para a LiteNetLib. Sequenced = sem garantia de entrega,
    /// e pacotes mais velhos que o último recebido são descartados.
    /// </summary>
    private static DeliveryMethod ToDeliveryMethod(MessageType type)
    {
        return MessageDelivery.IsReliable(type) ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Sequenced;
    }
}

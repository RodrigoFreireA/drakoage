using Drako.Core.Ecs;
using Drako.Protocol;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game;
using LiteNetLib;
using Drako.Server.Persistence;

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
    private readonly PersistenceWorker _persistence;
    private readonly HashSet<int> _pendingLogins = new();
    private readonly Dictionary<string, int> _onlineAccounts = new(StringComparer.OrdinalIgnoreCase);

    // Jogadores que já mandaram Hello e têm entidade no mundo.
    private readonly Dictionary<int, Entity> _entityByPeerId = new();
    private readonly Dictionary<int, NetPeer> _peerById = new();

    /// <summary>Associa a simulação e persistência aos eventos de rede.</summary>
    public GameServer(GameSimulation simulation, PersistenceWorker persistence)
    {
        _simulation = simulation;
        _persistence = persistence;
        _netManager = new NetManager(_listener);

        _listener.ConnectionRequestEvent += request => request.AcceptIfKey(ProtocolInfo.ConnectionKey);
        _listener.PeerConnectedEvent += OnPeerConnected;
        _listener.PeerDisconnectedEvent += OnPeerDisconnected;
        _listener.NetworkReceiveEvent += OnNetworkReceive;
    }

    /// <summary>Retorna quantos jogadores possuem entidade ativa no mundo.</summary>
    public int PlayerCount => _entityByPeerId.Count;

    /// <summary>Abre o servidor UDP na porta informada.</summary>
    public void Start(int port)
    {
        if (!_netManager.Start(port))
        {
            throw new InvalidOperationException($"Não foi possível abrir a porta UDP {port}.");
        }
    }

    /// <summary>Encerra o servidor UDP.</summary>
    public void Stop()
    {
        _netManager.Stop();
    }

    /// <summary>Aplica na thread principal os logins concluídos pelo worker.</summary>
    public void ProcessCompletedLogins()
    {
        while (_persistence.CompletedLogins.TryDequeue(out CompletedLogin? completed))
        {
            _pendingLogins.Remove(completed.PeerId);
            if (!_peerById.TryGetValue(completed.PeerId, out NetPeer? peer))
            {
                continue;
            }

            LoginResult result = completed.Result;
            if (!result.Success)
            {
                RejectLogin(peer, result.Reason);
                Console.WriteLine($"[login] rejeitado peer {peer.Id}: {result.Reason}");
                continue;
            }
            // O worker pode ter validado a senha enquanto outra sessão entrava.
            if (_onlineAccounts.ContainsKey(result.AccountName))
            {
                RejectLogin(peer, "Conta já está online");
                continue;
            }
            CharacterRecord? saved = result.Character;
            float center = WorldSettings.MapSizeMeters / 2f;
            float x = saved?.X ?? center + Random.Shared.NextSingle() * 20f - 10f;
            float z = saved?.Z ?? center + Random.Shared.NextSingle() * 20f - 10f;
            // Posições externas ao mapa ou não finitas não podem entrar na simulação.
            x = Math.Clamp(float.IsFinite(x) ? x : center, 0f, WorldSettings.MapSizeMeters);
            z = Math.Clamp(float.IsFinite(z) ? z : center, 0f, WorldSettings.MapSizeMeters);
            float yaw = saved != null && float.IsFinite(saved.Yaw) ? saved.Yaw : 0f;
            Entity entity = _simulation.SpawnPlayer(peer.Id, result.AccountId, saved?.Name ?? result.AccountName, x, z, yaw);
            if (saved?.Items != null) _simulation.RestoreInventory(entity, saved.Items);
            _entityByPeerId[peer.Id] = entity;
            _onlineAccounts[result.AccountName] = peer.Id;
            Send(peer, new WelcomeMessage(entity.Id, _simulation.CurrentTick));
            Send(peer, _simulation.BuildInventoryUpdate(entity));
            string origin = saved != null ? "posição salva" : "personagem novo";
            Console.WriteLine($"[login] conta {result.AccountId} ({result.AccountName}) entrou como entidade {entity.Id} em ({x:F1}, {z:F1}), {origin}");
        }
    }

    /// <summary>Agenda o salvamento de todos os jogadores ativos.</summary>
    public void SaveAllPlayers()
    {
        var characters = _entityByPeerId.Values.Select(_simulation.CaptureCharacter).ToArray();
        if (characters.Length > 0)
        {
            _persistence.RequestSave(characters);
        }

        Console.WriteLine($"[persistência] salvamento solicitado: {characters.Length} personagem(ns)");
    }

    /// <summary>Processa pacotes recebidos. Chame com frequência (a cada volta do laço principal).</summary>
    public void PollNetwork()
    {
        _netManager.PollEvents();
    }

    /// <summary>Envia a cada jogador as entidades perto dele. Chame uma vez por tick, depois de simular.</summary>
    public void SendSnapshots()
    {
        foreach (KeyValuePair<int, Entity> pair in _entityByPeerId)
        {
            SnapshotMessage snapshot = _simulation.BuildSnapshotFor(pair.Value);
            NetPeer peer = _peerById[pair.Key];
            Send(peer, snapshot);
            HashSet<int> visibleIds = snapshot.Entities.Select(state => state.EntityId).ToHashSet();
            foreach (CombatEventMessage combatEvent in _simulation.LastTickCombatEvents)
            {
                if (visibleIds.Contains(combatEvent.AttackerId) || visibleIds.Contains(combatEvent.TargetId)) Send(peer, combatEvent);
            }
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
        _pendingLogins.Remove(peer.Id);
        if (_entityByPeerId.Remove(peer.Id, out Entity entity))
        {
            CharacterRecord character = _simulation.CaptureCharacter(entity);
            _persistence.RequestSave(new[] { character });
            Console.WriteLine($"[persistência] salvando {character.Name} ao sair: ({character.X:F1}, {character.Z:F1})");
            string? accountName = _onlineAccounts.FirstOrDefault(pair => pair.Value == peer.Id).Key;
            if (accountName != null)
            {
                _onlineAccounts.Remove(accountName);
            }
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
                case MessageType.SelectTarget:
                    SelectTargetMessage selection = SelectTargetMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    if (_entityByPeerId.TryGetValue(peer.Id, out Entity selectingEntity))
                    {
                        _simulation.SelectTarget(selectingEntity, selection.TargetEntityId);
                    }
                    break;
                case MessageType.PickupLoot:
                    PickupLootMessage pickup = PickupLootMessage.Read(reader);
                    MessageSerializer.EnsureFullyRead(reader);
                    if (_entityByPeerId.TryGetValue(peer.Id, out Entity pickingEntity) && _simulation.PickupLoot(pickingEntity, pickup.LootEntityId))
                        Send(peer, _simulation.BuildInventoryUpdate(pickingEntity));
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

        if (_pendingLogins.Contains(peer.Id))
        {
            Console.WriteLine($"[login] rejeitado peer {peer.Id}: login já em andamento");
            RejectLogin(peer, "Login já está em andamento");
            return;
        }
        if (_onlineAccounts.ContainsKey(hello.AccountName))
        {
            Console.WriteLine($"[login] rejeitado peer {peer.Id}: conta {hello.AccountName} já está online");
            RejectLogin(peer, "Conta já está online");
            return;
        }
        _pendingLogins.Add(peer.Id);
        _persistence.RequestLogin(peer.Id, hello.AccountName, hello.Password);
    }

    /// <summary>
    /// Recusa o login enviando o motivo DENTRO do pacote de desconexão. Mandar LoginRejected e chamar
    /// Disconnect logo depois não funciona: a LiteNetLib descarta mensagens ainda na fila ao desconectar.
    /// </summary>
    private void RejectLogin(NetPeer peer, string reason)
    {
        byte[] rejection = MessageSerializer.Serialize(new LoginRejectedMessage(reason));
        _netManager.DisconnectPeer(peer, rejection);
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

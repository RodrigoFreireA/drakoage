using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game.Components;
using Drako.Server.Game.Systems;
using Drako.Server.Persistence;

namespace Drako.Server.Game;

/// <summary>
/// O mundo do jogo sem nada de rede: entidades, terreno e a ordem dos sistemas por tick.
/// A camada de rede (<see cref="Network.GameServer"/>) só chama os métodos públicos daqui.
/// </summary>
public sealed class GameSimulation
{
    private readonly List<ISystem> _systems;
    private readonly CombatSystem _combatSystem;
    private readonly List<(float X, float Z, uint Tick)> _monsterRespawns = new();

    public GameSimulation(Terrain terrain)
    {
        Terrain = terrain;
        // Jogadores só se movem ao consumir um frame; MovementSystem fica disponível para entidades não jogador.
        _combatSystem = new CombatSystem(terrain);
        _systems = new List<ISystem>
        {
            new PlayerInputSystem(terrain),
            new MovementSystem(terrain),
            new MonsterAISystem(terrain),
            _combatSystem,
        };
        SpawnInitialMonsters();
    }

    public World World { get; } = new();
    public Terrain Terrain { get; }
    public uint CurrentTick { get; private set; }
    public IReadOnlyList<CombatEventMessage> LastTickCombatEvents => _combatSystem.Events;

    public static GameSimulation CreateDefault() => new GameSimulation(MovementRules.CreateWorldTerrain());

    /// <summary>Cria a entidade de um jogador parado no ponto (x, z), já apoiada no terreno.</summary>
    public Entity SpawnPlayer(int peerId, long accountId, string name, float x, float z, float yaw = 0f)
    {
        Entity entity = World.CreateEntity();
        World.Set(entity, new Position { Value = new Vector3(x, Terrain.HeightAt(x, z), z), Yaw = yaw });
        World.Set(entity, new Player
        {
            PeerId = peerId,
            Name = name,
            AccountId = accountId,
            PendingInputs = new Queue<QueuedInput>(),
        });
        World.Set(entity, new Health { Current = CombatRules.PlayerHealth, Max = CombatRules.PlayerHealth });
        World.Set(entity, new Combatant { Damage = CombatRules.BasePlayerDamage, Range = CombatRules.MeleeRangeMeters, CooldownTicks = CombatRules.CooldownTicks });
        World.Set(entity, new Inventory());
        return entity;
    }

    public Entity SpawnPlayer(int peerId, string name, float x, float z) => SpawnPlayer(peerId, peerId, name, x, z);

    public CharacterRecord CaptureCharacter(Entity entity)
    {
        Player player = World.Get<Player>(entity);
        Position position = World.Get<Position>(entity);
        var inventory = World.Get<Inventory>(entity);
        return new CharacterRecord(player.AccountId, player.Name, position.Value.X, position.Value.Y, position.Value.Z, position.Yaw,
            inventory.Slots.Select(slot => slot is ItemStack stack ? (PersistedItemStack?)new PersistedItemStack(stack.ItemId, stack.Quantity) : null).ToArray());
    }

    public void RemoveEntity(Entity entity) => World.DestroyEntity(entity);

    /// <summary>
    /// Enfileira frames novos em ordem. Retorna quantos foram aceitos.
    /// </summary>
    public int ApplyInput(Entity entity, InputCommandMessage input)
    {
        if (!World.Has<Player>(entity))
        {
            return 0;
        }
        Player player = World.Get<Player>(entity);
        int accepted = 0;
        foreach (InputFrame frame in input.Frames)
        {
            if (frame.Sequence <= player.LastReceivedSequence ||
                !float.IsFinite(frame.DirectionX) || !float.IsFinite(frame.DirectionY) ||
                !float.IsFinite(frame.DirectionZ) || !float.IsFinite(frame.Yaw))
            {
                continue;
            }

            if (player.PendingInputs.Count >= Player.MaxQueuedInputs)
            {
                player.PendingInputs.Dequeue(); // Fila cheia: remove o frame mais antigo para preservar os recentes.
            }
            Vector3 direction = MovementRules.SanitizeDirection(frame.DirectionX, frame.DirectionZ);
            player.PendingInputs.Enqueue(new QueuedInput(frame.Sequence, direction, frame.Yaw));
            player.LastReceivedSequence = frame.Sequence;
            accepted++;
        }
        World.Set(entity, player);
        return accepted;
    }

    /// <summary>Avança a simulação um tick fixo.</summary>
    public void Tick(float deltaSeconds)
    {
        CurrentTick++;
        _combatSystem.CurrentTick = CurrentTick;
        foreach (ISystem system in _systems)
        {
            system.Update(World, deltaSeconds);
        }
        ScheduleDeadMonsters();
        RemoveExpiredLoot();
        RespawnMonsters();
    }

    public Entity SpawnMonster(float x, float z)
    {
        Entity entity = World.CreateEntity();
        x = Math.Clamp(x, 0f, Terrain.SizeMeters);
        z = Math.Clamp(z, 0f, Terrain.SizeMeters);
        Vector3 spawnPoint = new(x, Terrain.HeightAt(x, z), z);
        World.Set(entity, new Position { Value = spawnPoint });
        World.Set(entity, new Monster { TypeName = MonsterRules.WolfTypeName, SpawnPoint = spawnPoint, State = MonsterState.Idle });
        World.Set(entity, new Health { Current = MonsterRules.WolfHealth, Max = MonsterRules.WolfHealth });
        World.Set(entity, new Combatant { Damage = MonsterRules.WolfDamage, Range = MonsterRules.WolfRangeMeters, CooldownTicks = MonsterRules.WolfCooldownTicks });
        return entity;
    }

    private void SpawnInitialMonsters()
    {
        float center = WorldSettings.MapSizeMeters / 2f;
        uint seed = unchecked((uint)WorldSettings.TerrainSeed);
        for (int i = 0; i < MonsterRules.InitialWolfCount; i++)
        {
            uint hash = seed + (uint)i * 2654435761u;
            hash ^= hash >> 16;
            float angle = (i * 2.39996323f) + (hash & 0xffff) / 65535f;
            float radius = 20f + ((hash >> 16) & 0xffff) / 65535f * (MonsterRules.SpawnRadiusMeters - 20f);
            SpawnMonster(center + MathF.Cos(angle) * radius, center + MathF.Sin(angle) * radius);
        }
    }

    private void ScheduleDeadMonsters()
    {
        foreach (Entity entity in World.Store<Monster>().Entities().ToArray())
        {
            if (!World.Has<Dead>(entity)) continue;
            Monster monster = World.Get<Monster>(entity);
            CombatEventMessage? death = _combatSystem.Events.LastOrDefault(e => e.TargetId == entity.Id && e.TargetDied);
            IReadOnlyList<ItemStack> drops = WolfLootRules.Roll(CurrentTick, entity.Id);
            if (death != null && drops.Count > 0)
            {
                Entity lootEntity = World.CreateEntity();
                World.Set(lootEntity, World.Get<Position>(entity));
                World.Set(lootEntity, new Loot { Items = drops.ToList(), OwnerEntityId = death.AttackerId, CreatedTick = CurrentTick, ExpireTick = CurrentTick + 1200 });
            }
            _monsterRespawns.Add((monster.SpawnPoint.X, monster.SpawnPoint.Z, CurrentTick + MonsterRules.RespawnTicks));
            World.DestroyEntity(entity);
        }
    }

    private void RemoveExpiredLoot()
    {
        foreach (Entity entity in World.Store<Loot>().Entities().ToArray())
            if (CurrentTick >= World.Get<Loot>(entity).ExpireTick || World.Get<Loot>(entity).Items.Count == 0) World.DestroyEntity(entity);
    }

    public bool PickupLoot(Entity playerEntity, int lootEntityId)
    {
        Entity lootEntity = new(lootEntityId);
        if (!World.IsAlive(playerEntity) || !World.Has<Player>(playerEntity) || World.Has<Dead>(playerEntity) ||
            !World.Has<Health>(playerEntity) || World.Get<Health>(playerEntity).Current == 0 ||
            !World.IsAlive(lootEntity) || !World.Has<Loot>(lootEntity) || !World.Has<Position>(lootEntity) || !World.Has<Position>(playerEntity)) return false;
        Loot loot = World.Get<Loot>(lootEntity);
        if (CurrentTick >= loot.ExpireTick || (loot.OwnerEntityId != playerEntity.Id && CurrentTick < loot.CreatedTick + 600)) return false;
        if (!CombatRules.IsInRange(World.Get<Position>(playerEntity).Value, World.Get<Position>(lootEntity).Value, 3f)) return false;
        Inventory inventory = World.Get<Inventory>(playerEntity);
        bool changed = false;
        for (int i = loot.Items.Count - 1; i >= 0; i--)
        {
            ItemStack stack = loot.Items[i];
            ushort remainder = InventoryRules.Add(inventory.Slots, stack.ItemId, stack.Quantity);
            if (remainder != stack.Quantity) changed = true;
            if (remainder == 0) loot.Items.RemoveAt(i); else loot.Items[i] = stack with { Quantity = remainder };
        }
        World.Set(playerEntity, inventory);
        World.Set(lootEntity, loot);
        if (loot.Items.Count == 0) World.DestroyEntity(lootEntity);
        return changed;
    }

    public InventoryUpdateMessage BuildInventoryUpdate(Entity entity)
    {
        Inventory inventory = World.Get<Inventory>(entity);
        return new InventoryUpdateMessage(inventory.Slots.Select(slot => slot is ItemStack stack ? new InventorySlot(stack.ItemId, stack.Quantity) : default).ToArray());
    }

    public void RestoreInventory(Entity entity, IReadOnlyList<PersistedItemStack?> items)
    {
        if (!World.Has<Inventory>(entity)) return;
        Inventory inventory = World.Get<Inventory>(entity);
        for (int i = 0; i < Math.Min(items.Count, inventory.Slots.Length); i++)
            if (items[i] is PersistedItemStack stack) InventoryRules.Add(inventory.Slots, stack.ItemId, stack.Quantity);
    }

    private void RespawnMonsters()
    {
        for (int i = _monsterRespawns.Count - 1; i >= 0; i--)
        {
            var respawn = _monsterRespawns[i];
            if (CurrentTick < respawn.Tick) continue;
            SpawnMonster(respawn.X, respawn.Z);
            _monsterRespawns.RemoveAt(i);
        }
    }

    public bool SelectTarget(Entity entity, int targetId)
    {
        if (!World.IsAlive(entity) || !World.Has<Health>(entity) || World.Has<Dead>(entity))
        {
            return false;
        }
        if (targetId == 0)
        {
            World.Store<Target>().Remove(entity);
            return true;
        }
        var target = new Entity(targetId);
        if (targetId == entity.Id || !World.IsAlive(target) || !World.Has<Health>(target) ||
            World.Has<Dead>(target) || World.Get<Health>(target).Current == 0)
        {
            World.Store<Target>().Remove(entity);
            return false;
        }
        World.Set(entity, new Target { EntityId = targetId });
        return true;
    }

    public SnapshotMessage BuildSnapshotFor(Entity viewer)
    {
        List<EntityState> visible = InterestArea.CollectVisible(World, viewer, SnapshotMessage.MaxEntities);
        uint lastProcessedInput = World.Has<Player>(viewer) ? World.Get<Player>(viewer).LastProcessedSequence : 0;
        return new SnapshotMessage(CurrentTick, lastProcessedInput, visible);
    }
}

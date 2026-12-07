using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

public sealed class CombatSystem : ISystem
{
    private readonly Terrain _terrain;
    public CombatSystem(Terrain terrain)
    {
        _terrain = terrain;
    }
    public uint CurrentTick { get; set; }
    public List<CombatEventMessage> Events { get; } = new();

    public void Update(World world, float deltaSeconds)
    {
        Events.Clear();
        RespawnPlayers(world);
        foreach (Entity attacker in world.Store<Target>().Entities().ToArray())
        {
            if (!world.Has<Target>(attacker))
            {
                continue;
            }
            if (!world.Has<Combatant>(attacker) || !world.Has<Health>(attacker) || world.Has<Dead>(attacker))
            {
                continue;
            }
            Target target = world.Get<Target>(attacker);
            var targetEntity = new Entity(target.EntityId);
            if (!world.IsAlive(targetEntity) || !world.Has<Health>(targetEntity) || world.Has<Dead>(targetEntity))
            {
                continue;
            }
            Combatant combatant = world.Get<Combatant>(attacker);
            if (CurrentTick < combatant.NextAttackTick || combatant.Range < 0f ||
                !world.Has<Position>(attacker) || !world.Has<Position>(targetEntity))
            {
                continue;
            }
            if (!CombatRules.IsInRange(world.Get<Position>(attacker).Value, world.Get<Position>(targetEntity).Value, combatant.Range))
            {
                continue;
            }

            Health health = world.Get<Health>(targetEntity);
            ushort damage = System.Math.Min(combatant.Damage, health.Current);
            health.Current -= damage;
            world.Set(targetEntity, health);
            if (world.Has<Monster>(targetEntity) && world.Has<Player>(attacker) && health.Current > 0 &&
                MonsterAISystem.IsWithinLeash(world.Get<Position>(targetEntity).Value, world.Get<Monster>(targetEntity).SpawnPoint))
            {
                Monster monster = world.Get<Monster>(targetEntity);
                monster.State = MonsterState.Chase;
                world.Set(targetEntity, monster);
                world.Set(targetEntity, new Target { EntityId = attacker.Id });
            }
            combatant.NextAttackTick = CurrentTick + Math.Max(1u, combatant.CooldownTicks);
            world.Set(attacker, combatant);
            bool died = health.Current == 0;
            if (died)
            {
                world.Set(targetEntity, new Dead { Tick = CurrentTick });
                world.Store<Target>().Remove(targetEntity);
                ClearTargets(world, targetEntity.Id);
            }
            Events.Add(new CombatEventMessage(attacker.Id, targetEntity.Id, damage, died));
        }
    }

    private void RespawnPlayers(World world)
    {
        foreach (Entity entity in world.Store<Dead>().Entities().ToArray())
        {
            Dead dead = world.Get<Dead>(entity);
            if (dead.Tick >= CurrentTick || !world.Has<Player>(entity))
            {
                continue;
            }
            float center = WorldSettings.MapSizeMeters / 2f;
            Position position = world.Get<Position>(entity);
            position.Value = new Vector3(center, _terrain.HeightAt(center, center), center);
            world.Set(entity, position);
            Health health = world.Get<Health>(entity);
            health.Current = health.Max;
            world.Set(entity, health);
            world.Store<Dead>().Remove(entity);
        }
    }

    private static void ClearTargets(World world, int targetId)
    {
        foreach (Entity entity in world.Store<Target>().Entities().ToArray())
        {
            if (world.Get<Target>(entity).EntityId == targetId)
            {
                world.Store<Target>().Remove(entity);
            }
        }
    }
}

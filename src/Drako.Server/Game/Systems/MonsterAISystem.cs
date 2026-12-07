using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Server.Game.Components;

namespace Drako.Server.Game.Systems;

public sealed class MonsterAISystem : ISystem
{
    private readonly Terrain _terrain;
    public MonsterAISystem(Terrain terrain) => _terrain = terrain;

    public void Update(World world, float deltaSeconds)
    {
        foreach (Entity entity in world.Store<Monster>().Entities().ToArray())
        {
            if (world.Has<Dead>(entity)) continue;
            Monster monster = world.Get<Monster>(entity);
            Position position = world.Get<Position>(entity);
            if (monster.State == MonsterState.Idle)
            {
                Entity? nearest = FindNearestPlayer(world, position.Value, MonsterRules.AggroRangeMeters);
                if (nearest.HasValue)
                {
                    world.Set(entity, new Target { EntityId = nearest.Value.Id });
                    monster.State = MonsterState.Chase;
                }
            }

            if (monster.State == MonsterState.Chase)
            {
                if (!TryGetLivingTarget(world, entity, out Entity target) ||
                    HorizontalDistance(position.Value, monster.SpawnPoint) > MonsterRules.LeashRangeMeters)
                {
                    world.Store<Target>().Remove(entity);
                    monster.State = MonsterState.Return;
                }
                else
                {
                    Vector3 targetPosition = world.Get<Position>(target).Value;
                    if (!CombatRules.IsInRange(position.Value, targetPosition, MonsterRules.WolfRangeMeters))
                        position.Value = MoveToward(position.Value, targetPosition, deltaSeconds);
                }
            }

            if (monster.State == MonsterState.Return)
            {
                world.Store<Target>().Remove(entity);
                if (HorizontalDistance(position.Value, monster.SpawnPoint) <= MonsterRules.WolfSpeedMetersPerSecond * deltaSeconds)
                {
                    position.Value = monster.SpawnPoint;
                    Health health = world.Get<Health>(entity);
                    health.Current = health.Max;
                    world.Set(entity, health);
                    monster.State = MonsterState.Idle;
                }
                else position.Value = MoveToward(position.Value, monster.SpawnPoint, deltaSeconds);
            }
            world.Set(entity, position);
            world.Set(entity, monster);
        }
    }

    public static bool IsWithinLeash(Vector3 position, Vector3 spawnPoint) =>
        HorizontalDistance(position, spawnPoint) <= MonsterRules.LeashRangeMeters;

    private Vector3 MoveToward(Vector3 position, Vector3 destination, float deltaSeconds)
    {
        Vector3 direction = MovementRules.SanitizeDirection(destination.X - position.X, destination.Z - position.Z);
        return MovementRules.Move(position, MovementRules.VelocityFor(direction, MonsterRules.WolfSpeedMetersPerSecond), deltaSeconds, _terrain);
    }

    private static Entity? FindNearestPlayer(World world, Vector3 position, float range)
    {
        Entity? nearest = null;
        float nearestDistance = range * range;
        foreach (Entity player in world.Store<Player>().Entities())
        {
            if (!IsLiving(world, player)) continue;
            Vector3 candidate = world.Get<Position>(player).Value;
            float distance = HorizontalDistanceSquared(position, candidate);
            if (distance <= nearestDistance) { nearest = player; nearestDistance = distance; }
        }
        return nearest;
    }

    private static bool TryGetLivingTarget(World world, Entity monster, out Entity target)
    {
        target = default;
        if (!world.Has<Target>(monster)) return false;
        target = new Entity(world.Get<Target>(monster).EntityId);
        return world.Has<Player>(target) && IsLiving(world, target);
    }

    private static bool IsLiving(World world, Entity entity) => world.IsAlive(entity) && world.Has<Health>(entity) &&
        !world.Has<Dead>(entity) && world.Get<Health>(entity).Current > 0 && world.Has<Position>(entity);

    private static float HorizontalDistance(Vector3 a, Vector3 b) => MathF.Sqrt(HorizontalDistanceSquared(a, b));
    private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
    {
        float x = a.X - b.X, z = a.Z - b.Z;
        return x * x + z * z;
    }
}

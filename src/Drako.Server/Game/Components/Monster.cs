using Drako.Core.Math;

namespace Drako.Server.Game.Components;

public enum MonsterState : byte
{
    Idle,
    Chase,
    Return,
}

public struct Monster
{
    public string TypeName;
    public Vector3 SpawnPoint;
    public MonsterState State;
    public uint RespawnTick;
}

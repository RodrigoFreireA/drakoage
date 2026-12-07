namespace Drako.Server.Game.Components;

public struct Combatant
{
    public ushort Damage;
    public float Range;
    public uint CooldownTicks;
    public uint NextAttackTick;
}

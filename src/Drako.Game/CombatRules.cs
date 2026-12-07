using Drako.Core.Math;

namespace Drako.Game;

public static class CombatRules
{
    public const float MeleeRangeMeters = 2.5f;
    public const uint CooldownTicks = 20;
    public const ushort BasePlayerDamage = 10;
    public const ushort PlayerHealth = 100;

    public static bool IsInRange(Vector3 a, Vector3 b, float range)
    {
        if (range < 0f || !float.IsFinite(range))
        {
            return false;
        }
        float x = a.X - b.X;
        float y = a.Y - b.Y;
        float z = a.Z - b.Z;
        return x * x + y * y + z * z <= range * range;
    }
}

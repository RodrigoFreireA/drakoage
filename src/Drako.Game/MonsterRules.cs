namespace Drako.Game;

/// <summary>Dados e limites de comportamento dos monstros.</summary>
public static class MonsterRules
{
    public const string WolfTypeName = "Lobo";
    public const ushort WolfHealth = 40;
    public const ushort WolfDamage = 4;
    public const float WolfRangeMeters = 2f;
    public const uint WolfCooldownTicks = 30;
    public const float WolfSpeedMetersPerSecond = 3f;
    public const float AggroRangeMeters = 10f;
    public const float LeashRangeMeters = 25f;
    public const uint RespawnTicks = 600;
    public const int InitialWolfCount = 20;
    public const float SpawnRadiusMeters = 100f;
}

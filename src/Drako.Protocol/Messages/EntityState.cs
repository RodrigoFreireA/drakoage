namespace Drako.Protocol.Messages;

/// <summary>Estado visível de uma entidade dentro de um snapshot. Ocupa 25 bytes.</summary>
public readonly record struct EntityState(int EntityId, float X, float Y, float Z, float Yaw, EntityKind Kind, ushort Health, ushort MaxHealth)
{
    public const int SizeInBytes = 4 + 4 * 4 + 1 + 2 + 2;

    public void Write(BinaryWriter writer)
    {
        writer.Write(EntityId);
        writer.Write(X);
        writer.Write(Y);
        writer.Write(Z);
        writer.Write(Yaw);
        writer.Write((byte)Kind);
        writer.Write(Health);
        writer.Write(MaxHealth);
    }

    public static EntityState Read(BinaryReader reader)
    {
        int entityId = reader.ReadInt32();
        float x = reader.ReadSingle();
        float y = reader.ReadSingle();
        float z = reader.ReadSingle();
        float yaw = reader.ReadSingle();
        EntityKind kind = (EntityKind)reader.ReadByte();
        ushort health = reader.ReadUInt16();
        ushort maxHealth = reader.ReadUInt16();
        return new EntityState(entityId, x, y, z, yaw, kind, health, maxHealth);
    }
}

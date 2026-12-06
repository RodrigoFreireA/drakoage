namespace Drako.Protocol.Messages;

/// <summary>Estado visível de uma entidade dentro de um snapshot. Ocupa 20 bytes.</summary>
public readonly record struct EntityState(int EntityId, float X, float Y, float Z, float Yaw)
{
    public const int SizeInBytes = 4 + 4 * 4;

    public void Write(BinaryWriter writer)
    {
        writer.Write(EntityId);
        writer.Write(X);
        writer.Write(Y);
        writer.Write(Z);
        writer.Write(Yaw);
    }

    public static EntityState Read(BinaryReader reader)
    {
        int entityId = reader.ReadInt32();
        float x = reader.ReadSingle();
        float y = reader.ReadSingle();
        float z = reader.ReadSingle();
        float yaw = reader.ReadSingle();
        return new EntityState(entityId, x, y, z, yaw);
    }
}

namespace Drako.Protocol.Messages;

/// <summary>
/// Foto do mundo num tick, só com as entidades perto do jogador que recebe.
/// Precisa caber num único pacote UDP (~1200 bytes), por isso o limite de entidades.
/// </summary>
public sealed record SnapshotMessage(uint Tick, IReadOnlyList<EntityState> Entities) : IMessage
{
    /// <summary>7 bytes de cabeçalho (tipo + tick + contagem) + 50 * 20 bytes = 1007 bytes, abaixo do MTU seguro.</summary>
    public const int MaxEntities = 50;

    public MessageType Type => MessageType.Snapshot;

    public void WriteBody(BinaryWriter writer)
    {
        if (Entities.Count > MaxEntities)
        {
            throw new InvalidOperationException($"Snapshot com {Entities.Count} entidades; o máximo é {MaxEntities}.");
        }
        writer.Write(Tick);
        writer.Write((ushort)Entities.Count);
        foreach (EntityState entity in Entities)
        {
            entity.Write(writer);
        }
    }

    public static SnapshotMessage Read(BinaryReader reader)
    {
        uint tick = reader.ReadUInt32();
        int count = reader.ReadUInt16();
        if (count > MaxEntities)
        {
            throw new InvalidDataException($"Snapshot com {count} entidades; o máximo é {MaxEntities}.");
        }
        var entities = new List<EntityState>(count);
        for (int i = 0; i < count; i++)
        {
            entities.Add(EntityState.Read(reader));
        }
        return new SnapshotMessage(tick, entities);
    }
}

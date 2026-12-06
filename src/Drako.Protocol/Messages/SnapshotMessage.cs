namespace Drako.Protocol.Messages;

/// <summary>
/// Foto do mundo num tick, só com as entidades perto do jogador que recebe.
/// LastProcessedInputSequence diz qual foi o último input deste jogador já aplicado pelo servidor;
/// o cliente usa isso para corrigir a própria predição (reconciliação).
/// Precisa caber num único pacote UDP, por isso o limite de entidades.
/// </summary>
public sealed record SnapshotMessage(uint Tick, uint LastProcessedInputSequence, IReadOnlyList<EntityState> Entities) : IMessage
{
    /// <summary>11 bytes de cabeçalho (tipo + tick + sequência + contagem) + 50 * 20 bytes = 1011 bytes, abaixo do MTU seguro.</summary>
    public const int MaxEntities = 50;

    public MessageType Type => MessageType.Snapshot;

    public void WriteBody(BinaryWriter writer)
    {
        if (Entities.Count > MaxEntities)
        {
            throw new InvalidOperationException($"Snapshot com {Entities.Count} entidades; o máximo é {MaxEntities}.");
        }
        writer.Write(Tick);
        writer.Write(LastProcessedInputSequence);
        writer.Write((ushort)Entities.Count);
        foreach (EntityState entity in Entities)
        {
            entity.Write(writer);
        }
    }

    public static SnapshotMessage Read(BinaryReader reader)
    {
        uint tick = reader.ReadUInt32();
        uint lastProcessedInputSequence = reader.ReadUInt32();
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
        return new SnapshotMessage(tick, lastProcessedInputSequence, entities);
    }
}

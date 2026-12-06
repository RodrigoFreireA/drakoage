namespace Drako.Protocol.Messages;

/// <summary>Um passo de movimento enviado pelo cliente.</summary>
public readonly record struct InputFrame(uint Sequence, float DirectionX, float DirectionY, float DirectionZ, float Yaw)
{
    public const int SizeInBytes = 20;

    public void Write(BinaryWriter writer)
    {
        writer.Write(Sequence);
        writer.Write(DirectionX);
        writer.Write(DirectionY);
        writer.Write(DirectionZ);
        writer.Write(Yaw);
    }

    public static InputFrame Read(BinaryReader reader)
    {
        return new InputFrame(reader.ReadUInt32(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
    }
}

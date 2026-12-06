namespace Drako.Protocol.Messages;

/// <summary>Até três passos recentes; a redundância recupera frames perdidos sem entrega garantida.</summary>
public sealed record InputCommandMessage(IReadOnlyList<InputFrame> Frames) : IMessage
{
    public const int MaxFrames = 3;

    public MessageType Type => MessageType.InputCommand;

    public void WriteBody(BinaryWriter writer)
    {
        ValidateFrameCount(Frames.Count);
        writer.Write((byte)Frames.Count);
        foreach (InputFrame frame in Frames)
        {
            frame.Write(writer);
        }
    }

    public static InputCommandMessage Read(BinaryReader reader)
    {
        int count = reader.ReadByte();
        ValidateFrameCount(count);
        var frames = new List<InputFrame>(count);
        for (int i = 0; i < count; i++)
        {
            frames.Add(InputFrame.Read(reader));
        }
        return new InputCommandMessage(frames);
    }

    private static void ValidateFrameCount(int count)
    {
        if (count is < 1 or > MaxFrames)
        {
            throw new InvalidDataException($"InputCommand deve conter de 1 a {MaxFrames} frames.");
        }
    }
}

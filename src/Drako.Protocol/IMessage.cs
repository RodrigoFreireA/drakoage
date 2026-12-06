namespace Drako.Protocol;

/// <summary>
/// Toda mensagem sabe seu tipo e escreve o próprio corpo (sem o byte de tipo).
/// A leitura é um método estático Read(BinaryReader) em cada mensagem.
/// </summary>
public interface IMessage
{
    MessageType Type { get; }
    void WriteBody(BinaryWriter writer);
}

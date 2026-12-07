using Drako.Protocol;
using Drako.Protocol.Messages;

namespace Drako.Tests;

public class ProtocolTests
{
    [Fact]
    public void HelloRoundTrip()
    {
        var original = new HelloMessage(ProtocolInfo.Version, "Drako", "senha123");

        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);

        Assert.Equal(MessageType.Hello, type);
        Assert.Equal(original, HelloMessage.Read(reader));
    }

    [Fact]
    public void LoginRejectedRoundTrip()
    {
        var original = new LoginRejectedMessage("Conta ou senha inválida");
        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);
        Assert.Equal(MessageType.LoginRejected, type);
        Assert.Equal(original, LoginRejectedMessage.Read(reader));
    }

    [Theory]
    [InlineData("ab", "senha-valida")]
    [InlineData("NomeMuitoLongoQueExcedeLimitePermitido123", "senha-valida")]
    [InlineData("Drako", "12345")]
    [InlineData("Drako", "12345678901234567890123456789012345678901234567890123456789012345")]
    public void HelloRejectsAccountAndPasswordOutsideLimits(string account, string password)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(ProtocolInfo.Version);
            writer.Write(account);
            writer.Write(password);
        }
        stream.Position = 0;
        using var reader = new BinaryReader(stream);
        Assert.Throws<InvalidDataException>(() => HelloMessage.Read(reader));
    }

    [Fact]
    public void WelcomeRoundTrip()
    {
        var original = new WelcomeMessage(EntityId: 42, ServerTick: 123456);

        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);

        Assert.Equal(MessageType.Welcome, type);
        Assert.Equal(original, WelcomeMessage.Read(reader));
    }

    [Fact]
    public void InputCommandRoundTrip()
    {
        var original = new InputCommandMessage(new[] { new InputFrame(7, 0.6f, 0f, -0.8f, 1.5f) });

        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);

        Assert.Equal(MessageType.InputCommand, type);
        Assert.Equal(original.Frames, InputCommandMessage.Read(reader).Frames);
    }

    [Fact]
    public void InputCommandRoundTripWithThreeFrames()
    {
        var original = new InputCommandMessage(new[]
        {
            new InputFrame(5, 1f, 0f, 0f, 0.1f),
            new InputFrame(6, 0f, 0f, 1f, 0.2f),
            new InputFrame(7, -1f, 0f, 0f, 0.3f),
        });
        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);
        Assert.Equal(MessageType.InputCommand, type);
        Assert.Equal(original.Frames, InputCommandMessage.Read(reader).Frames);
    }

    [Fact]
    public void InputCommandRejectsFrameCountsOutsideOneToThree()
    {
        Assert.Throws<InvalidDataException>(() => new InputCommandMessage(Array.Empty<InputFrame>()).WriteBody(new BinaryWriter(new MemoryStream())));
        using var stream = new MemoryStream(new byte[] { 0 });
        using var reader = new BinaryReader(stream);
        Assert.Throws<InvalidDataException>(() => InputCommandMessage.Read(reader));
    }

    [Fact]
    public void SnapshotRoundTrip()
    {
        var entities = new List<EntityState>
        {
            new(1, 10f, 2.5f, 20f, 0.1f, EntityKind.Player, 80, 100),
            new(2, 512f, 30f, 600.25f, -3f, EntityKind.Monster, 0, 0),
        };
        var original = new SnapshotMessage(Tick: 99, LastProcessedInputSequence: 41, entities);

        byte[] bytes = MessageSerializer.Serialize(original);
        using BinaryReader reader = MessageSerializer.OpenReader(bytes, out MessageType type);
        SnapshotMessage read = SnapshotMessage.Read(reader);

        Assert.Equal(MessageType.Snapshot, type);
        Assert.Equal(99u, read.Tick);
        Assert.Equal(41u, read.LastProcessedInputSequence);
        Assert.Equal(entities, read.Entities);
        Assert.Equal(25, EntityState.SizeInBytes);
        Assert.Equal(1 + 4 + 4 + 2 + 2 * EntityState.SizeInBytes, bytes.Length);
    }

    [Fact]
    public void FullSnapshotFitsInOneUdpPacket()
    {
        var entities = Enumerable.Range(1, SnapshotMessage.MaxEntities).Select(i => new EntityState(i, 0f, 0f, 0f, 0f, EntityKind.Player, 100, 100)).ToList();
        byte[] bytes = MessageSerializer.Serialize(new SnapshotMessage(1, 0, entities));
        Assert.Equal(1011, bytes.Length);
        Assert.True(bytes.Length <= 1200, $"Snapshot cheio tem {bytes.Length} bytes");
    }

    [Fact]
    public void SelectTargetRoundTrip()
    {
        var original = new SelectTargetMessage(42);
        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);
        Assert.Equal(MessageType.SelectTarget, type);
        Assert.Equal(original, SelectTargetMessage.Read(reader));
    }

    [Fact]
    public void CombatEventRoundTrip()
    {
        var original = new CombatEventMessage(3, 8, 10, true);
        using BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(original), out MessageType type);
        Assert.Equal(MessageType.CombatEvent, type);
        Assert.Equal(original, CombatEventMessage.Read(reader));
    }

    [Fact]
    public void LootMessagesRoundTrip()
    {
        var pickup = new PickupLootMessage(123);
        using (BinaryReader reader = MessageSerializer.OpenReader(MessageSerializer.Serialize(pickup), out MessageType pickupType))
        {
            Assert.Equal(MessageType.PickupLoot, pickupType);
            Assert.Equal(pickup, PickupLootMessage.Read(reader));
        }
        var update = new InventoryUpdateMessage(Enumerable.Range(0, 20).Select(i => new InventorySlot((ushort)(i == 0 ? 1 : 0), (ushort)(i == 0 ? 3 : 0))).ToArray());
        using BinaryReader inventoryReader = MessageSerializer.OpenReader(MessageSerializer.Serialize(update), out MessageType inventoryType);
        Assert.Equal(MessageType.InventoryUpdate, inventoryType);
        Assert.Equal(update.Slots, InventoryUpdateMessage.Read(inventoryReader).Slots);
        Assert.True(MessageDelivery.IsReliable(MessageType.PickupLoot));
        Assert.True(MessageDelivery.IsReliable(MessageType.InventoryUpdate));
    }

    [Fact]
    public void LoginIsReliableAndMovementIsNot()
    {
        Assert.True(MessageDelivery.IsReliable(MessageType.Hello));
        Assert.True(MessageDelivery.IsReliable(MessageType.Welcome));
        Assert.True(MessageDelivery.IsReliable(MessageType.SelectTarget));
        Assert.True(MessageDelivery.IsReliable(MessageType.CombatEvent));
        Assert.False(MessageDelivery.IsReliable(MessageType.InputCommand));
        Assert.False(MessageDelivery.IsReliable(MessageType.Snapshot));
    }

    [Fact]
    public void TruncatedPacketThrowsEndOfStream()
    {
        byte[] bytes = MessageSerializer.Serialize(new WelcomeMessage(1, 2));
        byte[] truncated = bytes.Take(3).ToArray();

        using BinaryReader reader = MessageSerializer.OpenReader(truncated, out _);
        Assert.Throws<EndOfStreamException>(() => WelcomeMessage.Read(reader));
    }
    [Fact]
    public void ExtraBytesAfterMessageAreRejected()
    {
        byte[] valid = MessageSerializer.Serialize(new WelcomeMessage(1, 2));
        byte[] withExtra = valid.Concat(new byte[] { 0xFF }).ToArray();

        using BinaryReader reader = MessageSerializer.OpenReader(withExtra, out _);
        WelcomeMessage.Read(reader);

        Assert.Throws<InvalidDataException>(() => MessageSerializer.EnsureFullyRead(reader));
    }

    [Fact]
    public void OversizedPacketIsRejected()
    {
        var oversized = new byte[ProtocolInfo.MaxPacketBytes + 1];
        oversized[0] = (byte)MessageType.Hello;

        Assert.Throws<InvalidDataException>(() => MessageSerializer.OpenReader(oversized, out _));
    }

    [Fact]
    public void CorruptedStringLengthIsAMalformedPacketError()
    {
        // Hello com versão válida e prefixo de tamanho do nome corrompido (7-bit encoding com bytes demais).
        byte[] packet = { (byte)MessageType.Hello, 1, 0, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF };

        using BinaryReader reader = MessageSerializer.OpenReader(packet, out _);
        Exception error = Record.Exception(() => HelloMessage.Read(reader));

        Assert.NotNull(error);
        Assert.True(MessageSerializer.IsMalformedPacketError(error), $"Exceção não tratada pelo servidor: {error.GetType().Name}");
    }
}

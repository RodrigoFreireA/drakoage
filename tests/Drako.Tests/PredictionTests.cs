using Drako.Client.Prediction;
using Drako.Core.Ecs;
using Drako.Core.Math;
using Drako.Game;
using Drako.Protocol.Messages;
using Drako.Protocol;
using Drako.Server.Game;
using Drako.Server.Game.Components;

namespace Drako.Tests;

public class PredictionTests
{
    private const float TickSeconds = 0.05f;

    [Fact]
    public void PredictionMatchesServerWhenInputsArriveInOrder()
    {
        // Servidor e cliente rodando lado a lado, sem rede: a predição deve bater exatamente.
        GameSimulation server = GameSimulation.CreateDefault();
        Entity player = server.SpawnPlayer(1, "a", 500f, 500f);
        var predictor = new LocalPlayerPredictor(server.Terrain, TickSeconds);
        predictor.Reconcile(server.World.Get<Position>(player).Value, lastProcessedSequence: 0);

        for (uint sequence = 1; sequence <= 30; sequence++)
        {
            float angle = sequence * 0.2f;
            Vector3 direction = MovementRules.SanitizeDirection(MathF.Sin(angle), MathF.Cos(angle));
            predictor.ApplyLocalInput(sequence, direction);
            server.ApplyInput(player, new InputCommandMessage(new[] { new InputFrame(sequence, direction.X, 0f, direction.Z, 0f) }));
            server.Tick(TickSeconds);
        }

        Vector3 serverPosition = server.World.Get<Position>(player).Value;
        float error = predictor.Reconcile(serverPosition, server.World.Get<Player>(player).LastProcessedSequence);

        Assert.Equal(0f, error, precision: 4);
        Assert.Equal(serverPosition, predictor.Position);
    }

    [Fact]
    public void ReconcileReplaysInputsTheServerHasNotSeen()
    {
        Terrain terrain = MovementRules.CreateWorldTerrain();
        var predictor = new LocalPlayerPredictor(terrain, TickSeconds);
        var start = new Vector3(500f, terrain.HeightAt(500f, 500f), 500f);
        predictor.Reconcile(start, 0);

        var east = new Vector3(1f, 0f, 0f);
        for (uint sequence = 1; sequence <= 4; sequence++)
        {
            predictor.ApplyLocalInput(sequence, east);
        }

        // Servidor confirmou só os 2 primeiros e diz que estamos 1 m mais ao sul que o previsto (correção).
        var serverPosition = new Vector3(500.5f, terrain.HeightAt(500.5f, 501f), 501f);
        predictor.Reconcile(serverPosition, lastProcessedSequence: 2);

        // Inputs 3 e 4 reaplicados a partir da posição do servidor: +0,5 m em X.
        Assert.Equal(2, predictor.PendingInputCount);
        Assert.Equal(501f, predictor.Position.X, precision: 3);
        Assert.Equal(501f, predictor.Position.Z, precision: 3);
    }

    [Fact]
    public void PredictionMatchesServerWithVariableInputDelays()
    {
        GameSimulation server = GameSimulation.CreateDefault();
        Entity player = server.SpawnPlayer(1, "a", 500f, 500f);
        var predictor = new LocalPlayerPredictor(server.Terrain, TickSeconds);
        predictor.Reconcile(server.World.Get<Position>(player).Value, 0);
        uint sequence = 1;
        for (int tick = 0; tick < 5; tick++)
        {
            if (tick % 2 == 1)
            {
                var frames = new List<InputFrame>();
                for (int i = 0; i < 2; i++)
                {
                    float x = sequence % 2 == 0 ? 1f : 0f;
                    float z = sequence % 2 == 0 ? 0f : 1f;
                    var frame = new InputFrame(sequence++, x, 0f, z, 0f);
                    frames.Add(frame);
                    predictor.ApplyLocalInput(frame.Sequence, new Vector3(x, 0f, z));
                }
                server.ApplyInput(player, new InputCommandMessage(frames));
            }
            server.Tick(TickSeconds);
        }
        while (server.World.Get<Player>(player).PendingInputs.Count > 0)
        {
            server.Tick(TickSeconds);
        }
        Assert.Equal(predictor.Position, server.World.Get<Position>(player).Value);
    }

    [Fact]
    public void InterpolatorReturnsMidpointBetweenSnapshots()
    {
        var interpolator = new SnapshotInterpolator(TickSeconds);
        var first = new SnapshotMessage(10, 0, new List<EntityState> { new(7, 100f, 0f, 200f, 0f, EntityKind.Player, 100, 100) });
        var second = new SnapshotMessage(11, 0, new List<EntityState> { new(7, 102f, 0f, 200f, 0f, EntityKind.Player, 100, 100) });

        // Snapshots recebidos sem atraso de rede: tick 10 no instante 0,5 s e tick 11 no instante 0,55 s.
        interpolator.Add(first, localTimeSeconds: 0.5);
        interpolator.Add(second, localTimeSeconds: 0.55);

        // Desenhamos 0,1 s no passado: no instante 0,625 s o alvo é o tick 10,5.
        List<EntityState> states = interpolator.StatesAt(0.625);

        Assert.Single(states);
        Assert.Equal(101f, states[0].X, precision: 2);
    }

    [Fact]
    public void InterpolatorHoldsLastKnownStateWhenNoNewerSnapshot()
    {
        var interpolator = new SnapshotInterpolator(TickSeconds);
        interpolator.Add(new SnapshotMessage(10, 0, new List<EntityState> { new(7, 100f, 0f, 200f, 0f, EntityKind.Player, 100, 100) }), 0.5);

        List<EntityState> states = interpolator.StatesAt(5.0); // muito depois, sem snapshots novos

        Assert.Equal(100f, states[0].X);
    }
}

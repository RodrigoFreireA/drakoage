using Drako.Core.Math;

namespace Drako.Server.Game.Components;

/// <summary>Um input recebido do cliente, já validado, esperando o próximo tick para ser aplicado.</summary>
public readonly record struct QueuedInput(uint Sequence, Vector3 Direction, float Yaw);

using Drako.Core.Math;

namespace Drako.Client.Prediction;

/// <summary>Input já aplicado localmente, guardado até o servidor confirmar que também o aplicou.</summary>
public readonly record struct PredictedInput(uint Sequence, Vector3 Direction, Vector3 PositionAfter);

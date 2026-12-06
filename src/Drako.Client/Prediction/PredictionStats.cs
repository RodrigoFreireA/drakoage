namespace Drako.Client.Prediction;

/// <summary>Resumo acumulado dos erros medidos durante reconciliações.</summary>
public sealed class PredictionStats
{
    public int ReconciliationCount { get; private set; }
    public int ErrorsAboveThresholdCount { get; private set; }
    public float AverageErrorMeters => ReconciliationCount == 0 ? 0f : _totalErrorMeters / ReconciliationCount;
    public float MaxErrorMeters { get; private set; }

    private float _totalErrorMeters;

    public void RecordReconciliation(float errorMeters)
    {
        ReconciliationCount++;
        _totalErrorMeters += errorMeters;
        if (errorMeters > 0.01f)
        {
            ErrorsAboveThresholdCount++;
        }
        MaxErrorMeters = MathF.Max(MaxErrorMeters, errorMeters);
    }
}

using Drako.Client.Prediction;

namespace Drako.Tests;

public sealed class PredictionStatsTests
{
    [Fact]
    public void RecordsCountAverageMaximumAndThreshold()
    {
        var stats = new PredictionStats();

        stats.RecordReconciliation(0.01f);
        stats.RecordReconciliation(0.03f);
        stats.RecordReconciliation(0.02f);

        Assert.Equal(3, stats.ReconciliationCount);
        Assert.Equal(2, stats.ErrorsAboveThresholdCount);
        Assert.Equal(0.02f, stats.AverageErrorMeters, 5);
        Assert.Equal(0.03f, stats.MaxErrorMeters, 5);
    }
}

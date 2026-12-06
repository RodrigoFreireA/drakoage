using Drako.Core.Time;

namespace Drako.Tests;

public class FixedTickLoopTests
{
    [Fact]
    public void TwentyHertzMeansFiftyMillisecondTicks()
    {
        var loop = new FixedTickLoop(20);
        Assert.Equal(0.05, loop.TickSeconds, precision: 10);
    }

    [Fact]
    public void RunsOneTickPerFullIntervalAndKeepsTheRemainder()
    {
        var loop = new FixedTickLoop(20);
        var ticks = new List<long>();

        int first = loop.Advance(0.12, tick => ticks.Add(tick));  // 2 ticks, sobram 0,02 s
        // 0,02 + 0,031 passa de 0,05 -> 1 tick. (Exatamente 0,03 cairia um pouco abaixo de 0,05 por arredondamento de double.)
        int second = loop.Advance(0.031, tick => ticks.Add(tick));

        Assert.Equal(2, first);
        Assert.Equal(1, second);
        Assert.Equal(new long[] { 1, 2, 3 }, ticks);
        Assert.Equal(3, loop.TickCount);
    }

    [Fact]
    public void DoesNotRunTickBeforeIntervalCompletes()
    {
        var loop = new FixedTickLoop(20);
        int ticksRun = loop.Advance(0.049, _ => { });
        Assert.Equal(0, ticksRun);
    }

    [Fact]
    public void LongStallIsCappedAndExcessTimeDiscarded()
    {
        var loop = new FixedTickLoop(20);

        int afterStall = loop.Advance(10.0, _ => { });  // 200 ticks de atraso
        int nextCall = loop.Advance(0.0, _ => { });

        Assert.Equal(FixedTickLoop.MaxTicksPerAdvance, afterStall);
        Assert.Equal(0, nextCall);
    }
}

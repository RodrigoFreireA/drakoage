namespace Drako.Core.Time;

/// <summary>
/// Transforma tempo real (variável) em ticks de duração fixa, usando um acumulador.
/// Tick fixo deixa a simulação determinística e igual em qualquer máquina.
/// Uso: a cada volta do laço principal, chame Advance com o tempo real que passou.
/// </summary>
public sealed class FixedTickLoop
{
    public const int DefaultTicksPerSecond = 20; // 20 Hz = 50 ms por tick

    /// <summary>
    /// Limite de ticks executados numa única chamada. Se o processo travar por muito tempo,
    /// descartamos o atraso em vez de tentar recuperar tudo (evita a "espiral da morte").
    /// </summary>
    public const int MaxTicksPerAdvance = 5;

    private double _accumulatedSeconds;

    public FixedTickLoop(int ticksPerSecond = DefaultTicksPerSecond)
    {
        if (ticksPerSecond <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
        }
        TickSeconds = 1.0 / ticksPerSecond;
    }

    /// <summary>Duração de um tick em segundos (0,05 em 20 Hz).</summary>
    public double TickSeconds { get; }

    /// <summary>Total de ticks já executados desde a criação.</summary>
    public long TickCount { get; private set; }

    /// <summary>
    /// Soma o tempo real decorrido e executa runTick uma vez para cada tick completo acumulado.
    /// runTick recebe o número do tick. Retorna quantos ticks rodaram nesta chamada.
    /// </summary>
    public int Advance(double elapsedSeconds, Action<long> runTick)
    {
        _accumulatedSeconds += elapsedSeconds;

        int ticksRun = 0;
        while (_accumulatedSeconds >= TickSeconds && ticksRun < MaxTicksPerAdvance)
        {
            _accumulatedSeconds -= TickSeconds;
            TickCount++;
            ticksRun++;
            runTick(TickCount);
        }

        if (ticksRun == MaxTicksPerAdvance && _accumulatedSeconds >= TickSeconds)
        {
            _accumulatedSeconds = 0; // atraso grande demais: descarta
        }
        return ticksRun;
    }
}

using System;

// Only the world uses this clock. Input, the hero and the E window use
// the normal physics step. Hit stop and pause suspend both clocks.
sealed class CounterTime
{
    public const float SlowRate = .2f, Hold = .8f, Recovery = .15f;
    float elapsed;
    public float Rate { get; private set; } = 1;
    public bool Active => Rate < 1;
    public float Strength => (1 - Rate) / (1 - SlowRate);

    public void Start()
    {
        elapsed = 0;
        Rate = SlowRate;
    }

    public void Reset()
    {
        elapsed = 0;
        Rate = 1;
    }

    static float SpeedAt(float t)
    {
        if (t <= Hold) return SlowRate;
        if (t >= Hold + Recovery - .00001f) return 1;
        float s = (t - Hold) / Recovery;
        return SlowRate + (1 - SlowRate) * s * s * (3 - 2 * s);
    }

    public void Advance(float dt, Fighter h)
    {
        if (!Active) return;
        // A counter started at the end of the window still owns the cut
        // back to normal speed. Punch() releases it on the contact tick.
        if (h.Action == Move.Punch && h.ReturnHit && !h.Connected) return;
        elapsed += dt;
        Rate = SpeedAt(elapsed);
    }

    // Guard timing is in player time. A nearby second attack must not turn
    // gold a full quarter of a slow world-second before it actually lands.
    public float WorldAhead(float seconds)
    {
        if (!Active) return seconds;
        if (elapsed + seconds <= Hold) return seconds * SlowRate;
        float total = 0;
        const float step = 1f / 60;
        for (float t = 0; t < seconds; t += step)
            total += SpeedAt(elapsed + t + step) * Math.Min(step, seconds - t);
        return total;
    }
}

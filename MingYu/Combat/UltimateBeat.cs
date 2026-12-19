using System;

// Presentation-only time warp for the first body hit by 万鬼归寂.
// It slows launched bodies and their impact fragments, never the shockwave,
// the hero, cooldowns, telegraphs or any combat clock. The bell's outward
// wave and every hit still run at their original real-time speed.
sealed class UltimateBeat
{
    public const float SlowRate = .34f, Hold = .16f, Recovery = .10f, Total = Hold + Recovery;
    float elapsed;
    public bool Active { get; private set; }
    public float Rate { get; private set; } = 1;
    public float Strength => Active ? (1 - Rate) / (1 - SlowRate) : 0;

    public void Start()
    {
        elapsed = 0;
        Rate = SlowRate;
        Active = true;
    }

    public void Advance(float dt)
    {
        if (!Active) return;
        elapsed += dt;
        if (elapsed >= Total - .00001f)
        {
            Active = false;
            Rate = 1;
            return;
        }
        if (elapsed <= Hold) { Rate = SlowRate; return; }
        float s = (elapsed - Hold) / Recovery;
        Rate = SlowRate + (1 - SlowRate) * s * s * (3 - 2 * s);
    }

    public void Reset()
    {
        Active = false;
        elapsed = 0;
        Rate = 1;
    }
}

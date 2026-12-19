using System;

// A whole-world breath at the end of an expedition room. Unlike a
// perfect parry this scales the hero as well: attacks, guards, cooldowns and
// even the final falling embers pass at the same slower rate. There is no
// counter window, damage bonus or input lock attached to this clock.
//
// The same real-time clock also choreographs the exit symbols: they are born
// from the final corpse, hover as a readable fan, fly to their doors, land,
// and only after that may the reward overlay open.
sealed class RoomClearBeat
{
    public const float SlowRate = .32f, Hold = 1.00f, Recovery = .25f, Total = Hold + Recovery;
    public const float EjectAt = .05f, FanAt = .32f, DepartAt = .62f, Arrival = .98f;
    public bool Triggered { get; private set; }
    public bool Active { get; private set; }
    public float Elapsed { get; private set; }
    public float Rate { get; private set; } = 1;
    public bool Landed => Triggered && Elapsed >= Arrival - .00001f;
    public float Strength => Triggered ? Math.Clamp((1 - Rate) / (1 - SlowRate), 0, 1) : 0;

    public void Start()
    {
        Triggered = true;
        Active = true;
        Elapsed = 0;
        Rate = SlowRate;
    }

    public void Reset()
    {
        Triggered = Active = false;
        Elapsed = 0;
        Rate = 1;
    }

    static float SpeedAt(float t)
    {
        if (t <= Hold) return SlowRate;
        if (t >= Total - .00001f) return 1;
        float s = (t - Hold) / Recovery;
        return SlowRate + (1 - SlowRate) * s * s * (3 - 2 * s);
    }

    public void Advance(float dt)
    {
        if (!Active) return;
        Elapsed += dt;
        if (Elapsed >= Total - .00001f)
        {
            Elapsed = Total;
            Active = false;
            Rate = 1;
            return;
        }
        Rate = SpeedAt(Elapsed);
    }
}

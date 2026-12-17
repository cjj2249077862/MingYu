using System;

// The last 150 ms of the red warning and the weapon's 100 ms travel
// share one input window. Damage is final once the weapon lands.
sealed class GuardState
{
    public const float Travel = .10f, Window = .25f;
    const float Rearm = .35f;
    float remaining, cooldown;
    bool queued, held, repeated;
    public bool Perfect => remaining > .00001f;

    public void Reset()
    {
        queued = held = repeated = false;
        remaining = cooldown = 0;
        PressAge = ResultAge = float.PositiveInfinity;
        Result = GuardResult.None;
    }

    // Capture before hit stop. A short press may already be up when physics polls.
    public void Capture(Command cmd)
    {
        queued |= cmd.GuardPressed || cmd.Guard && !held;
        held = cmd.Guard;
    }
    public void DiscardPress() => queued = false;
    public void Close() => remaining = 0;

    public void Tick(float dt, Fighter h)
    {
        remaining = Math.Max(0, remaining - dt);
        cooldown = Math.Max(0, cooldown - dt);
        PressAge += dt;
        ResultAge += dt;
        if (!queued) return;
        queued = false;
        if (Result == GuardResult.Missed && ResultAge <= .30f)
            Result = GuardResult.Late;
        if (Perfect) return;
        PressAge = 0;
        repeated = cooldown > .00001f;
        if (repeated || h.Stun > 0 || h.Action is Move.Dash or Move.Ultimate) return;
        remaining = Window;
        cooldown = Rearm;
    }

    // A tap can cut a normal swing immediately. Committed moves keep their
    // startup, but any time left on the original press carries into recovery.
    public static bool CanRaise(Fighter h) => h.Action switch
    {
        Move.Free or Move.Charge or Move.Swing => true,
        Move.Heavy => h.Age >= .15f,
        Move.Pull or Move.Punch => h.Connected,
        _ => false
    };

    public GuardResult Result { get; private set; }
    public float ResultAge { get; private set; }
    public float PressAge { get; private set; }

    // Only the duel tutorial consumes this feedback. Never change a settled hit.
    public void Record(bool guarding, bool facing)
    {
        ResultAge = 0;
        Result = (guarding, facing) switch
        {
            (true, false) => GuardResult.Rear,
            (true, true) when Perfect => GuardResult.Perfect,
            _ when repeated && PressAge < Window => GuardResult.Repeat,
            (true, true) => GuardResult.Block,
            _ when Perfect => GuardResult.Busy,
            _ when PressAge < .6f => GuardResult.Early,
            _ => GuardResult.Missed
        };
    }
}

enum GuardResult { None, Perfect, Block, Rear, Busy, Repeat, Early, Missed, Late }

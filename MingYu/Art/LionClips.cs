using Godot;
using static System.MathF;

// Times here are seconds in the exported 60 Hz Blender actions. The battle
// owns the clock, including buffered cancels, impact holds and slowed time.
readonly record struct LionClip(string Name, float Time, float Blend, bool LeftGrip = false)
{
    public static LionClip Sample(Fighter h, float clock, Vector2 move, float focus, bool title)
    {
        if (title) return new("Ready", clock % 2.4f, 0);
        float age = h.Age;
        if (h.Stun > 0) return new("Stagger", .4f - h.Stun, .022f);
        switch (h.Action)
        {
            case Move.Dash: return new("Dash", age, .023f);
            case Move.Swing when h.Chain == 2:
                return Timed("Finisher", h, Fighter.FinisherTime, 16, 31);
            case Move.Swing:
                return new(h.Chain == 0 ? "SweepOut" : "SweepBack", age, .042f);
            case Move.Pull:
                return Timed("Pull", h, Fighter.PullTime, 9, 19);
            case Move.Charge:
                return h.Full ? new("FullCharge", (age - Fighter.ChargeTime) % .8f, .025f)
                    : new("Charge", h.Charge, .046f);
            case Move.Heavy:
                return Timed("Heavy", h, Fighter.HeavyTime, 13, 32, h.Full ? .025f : .083f);
            case Move.Punch when h.ReturnHit:
                return Timed("Counter", h, CounterImpact.Contact, 9, 25, .032f, true);
            case Move.Punch:
                return Timed("Punch", h, Fighter.PunchTime, 12, 25, .045f, true);
            case Move.Ultimate:
                return Timed("Toll", h, Fighter.UltimateTime, 21, 37, .058f, true);
            case Move.Guard:
            case Move.Free when h.Counter > 0 && focus > .08f:
                float since = Fighter.CounterWindow - h.Counter;
                if (h.Counter > 0 && since < .3f)
                    return new("Deflect", since, 0, true);
                return new("Guard", clock % 1.2f, .046f, true);
        }
        if (!h.Stepping) return new("Idle", clock % 2.4f, .116f);
        float forward = h.Face.Dot(move), side = h.Face.Cross(move);
        string track = Abs(side) > Abs(forward) ? side > 0 ? "StepRight" : "StepLeft"
            : forward < 0 ? "Retreat" : "Run";
        // Preserve foot phase through direction changes.
        return new(track, (h.Stride / (5.88f * .23f)) % .5f, .082f);
    }

    static LionClip Timed(string name, Fighter h, float contact, int frame, int last,
        float blend = .046f, bool leftGrip = false)
    {
        // A 220 ms slam lies between Blender frames. Map each side of the
        // contact separately so the key at frame 13 lands exactly at 220 ms.
        float f = h.Age <= contact ? frame * h.Age / contact
            : Mathf.Lerp(frame, last, Mathf.Clamp((h.Age-contact) / (h.Length-contact), 0, 1));
        return new(name, f / 60, blend, leftGrip);
    }
}

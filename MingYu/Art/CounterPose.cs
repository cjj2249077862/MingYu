using Godot;
using static System.MathF;

// The player clip, bell follow-through and enemy reaction share the same
// contact. The game clock also owns the hold on a successful hit.
readonly record struct CounterPose(float Load = 0, float Strike = 0, float Release = 0,
    float Recoil = 0, float Kneel = 0, float Fracture = 0, Vector2 Shove = default)
{
    public float Extension => Strike * (1 - Release);
    public float Tension => Max(Load, Extension);

    public static CounterPose WindUp(float age)
    {
        float wind = Mathf.SmoothStep(0, .083f, age);
        float linear = Mathf.Clamp((age - .067f) / (CounterImpact.Contact - .067f), 0, 1);
        float strike = linear * linear;
        float release = Mathf.SmoothStep(CounterImpact.Contact + .044f, .42f, age);
        return new(wind * (1 - strike), strike, release);
    }

    public static CounterPose Reaction(Mob e)
    {
        if (!e.CounterBroken && e.Recoil <= 0) return default;
        float age = CounterImpact.Recoil - e.Recoil;
        // The pose is already loaded on the very first hit-stop frame.
        float kick = (.65f + .35f * Mathf.SmoothStep(0, .055f, age)) *
            (1 - Mathf.SmoothStep(.065f, e.CounterBroken ? .24f : CounterImpact.Recoil, age));
        float power = e.RecoilTier switch { CounterTier.Break => 1.16f, CounterTier.Marked => 1.07f, _ => .92f };
        float down = 0, fracture = 0;
        if (e.CounterBroken)
        {
            float fallen = CounterImpact.BrokenTime - e.Clock;
            float recover = Mathf.SmoothStep(0, .31f, e.Clock);
            down = Mathf.SmoothStep(.105f, CounterImpact.Fall, fallen) * recover;
            fracture = (.74f + .26f * Sin(PI * Min(1, fallen / .31f))) * recover;
        }
        return new(Recoil: kick * power, Kneel: down, Fracture: fracture, Shove: e.RecoilDir * (.29f * kick));
    }
}

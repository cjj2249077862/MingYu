using Godot;
using System;

enum CounterTier { None, Normal, Marked, Break }

// The bell strike and the shock hitting a body are two different events.
// Damage and stance still go through the same rules as the ordinary shockwave.
readonly record struct CounterImpact(CounterTier Tier, Vector2 Direction, bool Tough)
{
    public const float Contact = .15f, Travel = .05f, Recoil = .34f;
    public const float BrokenTime = 2.5f, Fall = .30f, SwordTime = BrokenTime - Fall;

    public float Stop => Tier switch { CounterTier.Break => .078f, CounterTier.Marked => .065f, _ => .060f };
    public Sound Sound => Tier switch
    {
        CounterTier.Break => Sound.CrownBreak,
        CounterTier.Marked => Sound.GoldShatter,
        _ => Sound.BodyBlow
    };
}

sealed partial class Battle
{
    public Action<CounterImpact> CounterLanded;

    void ReactToCounter(Pulse wave, Mob target, Vector2 direction, bool marked, bool broken)
    {
        CounterTier tier = broken ? CounterTier.Break : marked ? CounterTier.Marked : CounterTier.Normal;
        if (target.Tough)
        {
            target.Recoil = CounterImpact.Recoil;
            target.RecoilTier = tier;
            target.RecoilDir = direction;
        }
        float height = target.Boss ? 2.75f : target.Tough ? 1.85f : 1.1f;
        Effects?.Invoke(new(Effect.CounterHit, target.Pos, direction, height, .46f, 0xffca56,
            Tier: tier, Marked: marked));
        // Per-target particles, but only one sound, camera kick and hit stop for
        // the whole wave. An early grunt must not steal the King's finisher.
        if (tier > wave.Strongest.Tier || tier == wave.Strongest.Tier && target.Tough && !wave.Strongest.Tough)
            wave.Strongest = new(tier, direction, target.Tough);
    }

    void ResolveCounter(Pulse wave)
    {
        if (wave.Resolved || wave.Strongest.Tier == CounterTier.None) return;
        if (wave.Age < wave.Travel && wave.Strongest.Tier != CounterTier.Break)
            foreach (var foe in Foes)
                if (foe.Alive && !wave.Hit.Contains(foe.Id) && wave.Reaches(foe, wave.Radius)) return;

        wave.Resolved = true;
        var impact = wave.Strongest;
        Stop = Math.Max(Stop, impact.Stop);
        SoundAt(impact.Sound);
        CounterLanded?.Invoke(impact);
    }
}

using static System.Math;

// Separate transients keep the clink of the chain, bronze attack, body
// impact and landing readable. All samples are baked once on startup.
static class CounterSounds
{
    public static double Length(Sound s) => s switch
    {
        Sound.ChainPull => .18,
        Sound.Rebound => 2.1,
        Sound.BodyBlow => .47,
        Sound.GoldShatter => .91,
        Sound.CrownBreak => 2.36,
        Sound.SwordFall => 1.16,
        _ => 0
    };

    public static double Sample(Sound id, double t, double white, double noise)
    {
        double Ring(double hz, double decay, double wait = 0)
        {
            double a = t - wait;
            return a < 0 ? 0 : Sin(Tau * a * hz) * Exp(-a * decay);
        }
        double Drop(double hz, double sweep, double decay) =>
            Sin(Tau * (hz * t + sweep * (1 - Exp(-55 * t)))) * Exp(-decay * t);
        double Click(double wait, double hz)
        {
            double a = t - wait;
            return a < 0 ? 0 : .5 * white * Exp(-135 * a) + Ring(hz, 66, wait) + .35 * Ring(2.37 * hz, 82, wait);
        }
        if (id == Sound.ChainPull)
            return .52 * Click(0, 1293) + .38 * Click(.025, 1719) + .64 * Click(.059, 982) +
                noise * .75 * Sin(PI * Min(1, t / .15));
        if (id == Sound.Rebound)
            return .61 * Ring(167, 2.4) + .40 * Ring(405, 4.1) + .24 * Ring(620, 5.8) +
                .24 * Ring(915, 11) + .39 * Drop(114, 1.9, 23) + .47 * white * Exp(-90 * t);
        if (id == Sound.SwordFall)
            return Drop(77, 1.13, 14) + noise * 2.2 * Exp(-14 * t) + .68 * Ring(325, 6) +
                .44 * Ring(813, 8) + .45 * Click(.035, 893) + .27 * Click(.094, 741);

        // A short bass sweep with a midrange knock also reads on small speakers.
        double knock = 1.18 * Drop(63, 2.61, 13) + .69 * Drop(119, 1.33, 25) +
            1.48 * noise * Exp(-19 * t) + .58 * white * Exp(-73 * t);
        if (id == Sound.BodyBlow) return knock + .36 * Ring(184, 19);
        if (id == Sound.GoldShatter)
            return knock + .74 * Click(.008, 1540) + .51 * Click(.043, 1969) + .46 * Click(.076, 945) +
                .30 * Ring(1225, 7) + .21 * Ring(2343, 9, .045);
        return knock + .71 * Drop(49, .73, 5) + .53 * Ring(91, 1.65) + .23 * Ring(94, 1.8)
            + .34 * Ring(226, 3.1) + .37 * Click(.024, 762) + .43 * Click(.069, 515);
    }
}

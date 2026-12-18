using static System.Math;

// Generated once alongside the original bank, with a separate noise stream.
// Short transients sit above the low ring so a hit reads on laptop speakers.
static class CombatSounds
{
    public static double Length(Sound s) => s switch
    {
        Sound.SwingOut => .31, Sound.SwingBack => .255, Sound.Cut => .32, Sound.Backhand => .37,
        Sound.Drop => .26, Sound.Slam => .69, Sound.Charging => .7, Sound.ChargeReady => .52,
        Sound.Throw => .22, Sound.Hammer => .65, Sound.HammerFull => 1.35,
        Sound.Snare => .15, Sound.Clasp => .39, Sound.PulseHit => .32, Sound.MarkBurst => .77,
        Sound.Inhale => .35, Sound.GreatBell => 2.81, Sound.Avalanche => .86, _ => 0
    };
    public static float Level(Sound id) => id switch
    {
        Sound.SwingOut or Sound.SwingBack or Sound.Drop or Sound.Throw or Sound.Snare => -10,
        Sound.Clasp or Sound.ChargeReady or Sound.Inhale => -8,
        Sound.GreatBell or Sound.PulseHit or Sound.MarkBurst or Sound.Avalanche => -7,
        Sound.HammerFull or Sound.Slam => -4,
        _ => -5
    };

    public static double Sample(Sound id, double t, double white, double noise)
    {
        double Tone(double f, double decay, double start = 0)
        {
            double q = t - start;
            return q < 0 ? 0 : Sin(Tau * f * q) * Exp(-decay * q);
        }
        double Snap(double start, double f)
        {
            double q = t - start;
            return q < 0 ? 0 : .59 * white * Exp(-146 * q) + Tone(f, 67, start) + .39 * Tone(2.15 * f, 106, start);
        }
        double Bass(double pitch, double bend, double decay) =>
            Sin(Tau * (pitch * t + bend * (1 - Exp(-47 * t)))) * Exp(-decay * t);
        double Bronze(double pitch, double decay) => Tone(pitch, decay) + .29 * Tone(pitch * 1.021, decay * 1.1)
            + .47 * Tone(pitch * 2.38, decay * 1.72) + .33 * Tone(pitch * 3.75, decay * 2.3)
            + .18 * Tone(pitch * 5.43, decay * 3.4);
        double Air(double length, double f)
        {
            double k = t / length;
            return Pow(Max(0, Sin(PI * k)), 2) *
                (noise * 1.85 + white * .134 + .20 * Sin(Tau * f * t * (1.24 - .65 * k)));
        }
        double Stone() => 2.71 * noise * Exp(-13 * t) + .72 * white * Exp(-58 * t) +
            .4 * Snap(.055, 786) + .24 * Snap(.086, 497) + .12 * Snap(.158, 910);
        return id switch
        {
            Sound.SwingOut => Air(.31, 220) + .34 * Snap(.033, 1117) + .21 * Snap(.07, 1390),
            Sound.SwingBack => Air(.255, 307) + .3 * Snap(.021, 1556) + .32 * Snap(.047, 1090),
            Sound.Cut => 1.15 * Bass(96, 1.4, 24) + .65 * Bronze(289, 15) +
                1.31 * noise * Exp(-25 * t) + .55 * Snap(.009, 946),
            Sound.Backhand => 1.23 * Bass(77, 1.87, 19) + .54 * Bronze(211, 11) +
                1.47 * noise * Exp(-17 * t) + .7 * Snap(.005, 1267),
            Sound.Drop => .38 * Snap(.011, 982) + .49 * Snap(.063, 1431) + Air(.33, 160),
            Sound.Slam => 1.12 * Bass(63, 2.6, 12) + .81 * Bass(124, .9, 22) + Stone() + .43 * Bronze(154, 6),
            Sound.Charging => (t / .7) * (.61 * Sin(Tau * (118 * t + 73 * t * t)) +
                .26 * Sin(Tau * (242 * t + 142 * t * t)) + noise * (.87 + .43 * Sin(105 * t))),
            Sound.ChargeReady => .69 * Bronze(587.33, 8) + .48 * Tone(880, 6.5, .044) + .48 * Snap(.002, 2054),
            Sound.Throw => Air(.26, 147) + .49 * Snap(.02, 873),
            Sound.Hammer => Bass(72, 2.12, 17) + .83 * Stone() + .48 * Bronze(194, 6),
            Sound.HammerFull => 1.32 * Bass(52, 2.35, 8.2) + .66 * Bass(107, .85, 16) +
                Stone() + .71 * Bronze(110, 2.9) + .37 * Tone(57, 3.8, .065),
            Sound.Snare => .66 * Snap(.003, 895) + .52 * Snap(.035, 1178) + .49 * Snap(.059, 1464) +
                .43 * Snap(.078, 1730) + Air(.18, 430),
            Sound.Clasp => .88 * Snap(0, 1865) + .64 * Snap(.021, 1296) + .57 * Snap(.053, 971) +
                .38 * Snap(.10, 654) + .51 * Air(.178, 350) + .86 * Tone(122, 21, .124),
            Sound.PulseHit => Bass(87, 1.52, 22) + .49 * Bronze(216, 16) + noise * 2 * Exp(-24 * t),
            Sound.MarkBurst => .99 * Bass(79, 2.16, 16) + .74 * Snap(.002, 1552) + .59 * Snap(.023, 2370) +
                .43 * Snap(.062, 1047) + .36 * Tone(1175, 6) + .27 * Tone(1760, 7, .033),
            Sound.Inhale => Pow(t / .35, 1.32) * (2.2 * noise + .56 * Sin(Tau * (110 * t + 225 * t * t))),
            Sound.GreatBell => .93 * Bronze(98, 1.34) + .41 * Bronze(196, 1.76) + .46 * Tone(49, 1.96) +
                .34 * Tone(294, 2.18, .102) + Bass(61, 1.8, 15) + .68 * Snap(0, 592),
            Sound.Avalanche => 1.32 * Bass(49, 2.91, 6) + .74 * Bass(115, 1.32, 17) +
                1.88 * noise * Exp(-5 * t) + .41 * white * Exp(-18 * t) + .28 * Snap(.069, 847),
            _ => 0
        };
    }
}

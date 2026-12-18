using Godot;
using static System.Math;

// Bake these independently of the original combat noise and pitch streams.
static class ArtSounds
{
    public static float Level(Sound s) => s switch
    {
        Sound.OrbitTap => -15, Sound.Tide => -11,
        Sound.SoulLow or Sound.SoulMid or Sound.SoulHigh => -12,
        Sound.Chorus => -9, Sound.Rumble => -9, Sound.Descent => -6,
        Sound.Glass => -10, Sound.Spool => -13, Sound.Pluck => -10,
        Sound.Drum => -10, Sound.Procession => -9,
        _ => 0
    };

    public static AudioStreamWav Bake(Sound s, int rate)
    {
        double length = s switch
        {
            Sound.OrbitTap => .24, Sound.Chorus => 1.58, Sound.Descent => 1.39,
            Sound.Spool or Sound.Procession => 1.36, Sound.Glass => .93,
            Sound.Drum or Sound.Rumble => .72, _ => .48
        };
        var noise = new System.Random(1127 + (int)s);
        var pcm = new byte[(int)(rate * length) * 2];
        double low = 0;
        for (int j = 0; j < pcm.Length / 2; j++)
        {
            double t = j / (double)rate;
            double white = noise.NextDouble() * 2 - 1;
            low = low * .87 + white * .13;
            double Ping(double hz, double decay, double delay = 0)
            {
                double time = t - delay;
                if (time <= 0) return 0;
                return (Sin(Tau * hz * time) + .39 * Sin(Tau * hz * 2.35 * time) * Exp(-7 * time) +
                    .17 * Sin(Tau * hz * 4.28 * time) * Exp(-16 * time)) * Exp(-decay * time);
            }
            double Roll(double hz, double decay) => (Sin(Tau * (hz * t + 1.68 * (1 - Exp(-53 * t))))
                + 2.61 * low + .34 * white * Exp(-28 * t)) * Exp(-decay * t);
            double note = s switch
            {
                Sound.SoulLow => Ping(293.66, 7.5) + .44 * Ping(587.33, 11),
                Sound.SoulMid => Ping(392, 7.5) + .39 * Ping(784, 11),
                Sound.SoulHigh => Ping(440, 7.5) + .41 * Ping(880, 11),
                Sound.Chorus => Ping(146.83, 2.87) + .5 * Ping(440, 4.6, .056) + .27 * Ping(587.33, 4.3, .11),
                Sound.OrbitTap => .84 * Ping(739, 24) + .57 * Ping(1073, 48, .01) + .63 * Roll(145, 39),
                Sound.Tide => Ping(220, 9) + .65 * Roll(95, 16) + .4 * Ping(660, 14, .029),
                Sound.Rumble => .81 * Roll(63, 8.14) + .71 * Ping(135, 9.2, .04),
                Sound.Glass => Roll(82, 9) + .72 * Ping(587, 5) + .48 * Ping(987, 6, .07) + .3 * Ping(1760, 6, .12),
                Sound.Spool => .5 * Ping(349, 6.3) + .51 * Ping(415, 7, .19) + .55 * Ping(523, 6.5, .36)
                    + .52 * Ping(698, 7, .58),
                Sound.Pluck => Ping(220, 11) + .57 * Ping(466, 12, .043) + .6 * Roll(110, 16),
                Sound.Drum => 1.07 * Roll(63, 7) + .44 * Ping(126, 12),
                Sound.Procession => Ping(98, 2.4) + .47 * Ping(241, 3.3) + .31 * Ping(498, 3.1) +
                    .45 * Ping(102, 2.8, .11) + Roll(56, 9),
                _ => 1.17 * Roll(48, 5.7) + .74 * Ping(92, 3) + .33 * Ping(186, 4.5, .024)
            };
            short v = (short)(Tanh(note * .65) * 29000 * Min(1, t * 590) * Min(1, (length - t) * 39));
            pcm[2 * j] = (byte)v; pcm[2 * j + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Data = pcm };
    }
}

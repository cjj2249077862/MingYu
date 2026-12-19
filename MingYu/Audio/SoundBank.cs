using System;
using Godot;
using static System.Math;
using System.Collections.Generic;

// Offline synthesis at load time. Hit sounds never depend on external files.
sealed class SoundBank
{
    const int Rate = 24000;
    readonly AudioStreamPlayer[] voices = new AudioStreamPlayer[16];
    readonly (float db, float duck)[] gains = new (float, float)[16];
    readonly Dictionary<Sound, AudioStreamWav> clips = new();
    readonly AudioStreamWav[] strings = new AudioStreamWav[6];
    readonly Random rng = new(459);
    readonly Random combat = new(714);
    readonly AudioStreamPlayer charging = new() { VolumeDb = -13 };
    bool held;
    ulong last;
    int index, note;
    float timer, focus;
    public bool Muted;
    public void Stop()
    {
        Muted = true;
        charging.Stop(); charging.Stream = null;
        foreach (var player in voices) { player.Stop(); player.Stream = null; }
    }
    public void Close()
    {
        Stop();
        foreach (var clip in clips.Values) clip.Dispose();
        foreach (var clip in strings) clip.Dispose();
    }
    public SoundBank(Node parent)
    {
        for (int i = 0; i < voices.Length; i++) { var p = new AudioStreamPlayer(); parent.AddChild(p); voices[i] = p; }
        foreach (Sound s in Enum.GetValues<Sound>())
            clips[s] = ArtSounds.Level(s) < 0 ? ArtSounds.Bake(s, Rate) : Sample(s, 0);
        parent.AddChild(charging);
        charging.Stream = clips[Sound.Charging];
        for (int i = 0; i < strings.Length; i++) strings[i] = Sample(Sound.Select, new[] { 146.83, 174.61, 196, 220, 261.63, 293.66 }[i]);
    }
    AudioStreamWav Sample(Sound id, double pitch)
    {
        double counter = CounterSounds.Length(id);
        double weapon = CombatSounds.Length(id);
        var noiseSource = weapon > 0 ? combat : rng;
        double len = pitch > 0 ? 2.1 : counter > 0 ? counter : weapon > 0 ? weapon : id switch { Sound.Toll => 2.45, Sound.Parry => 2.1, Sound.Ding or Sound.Victory or Sound.Lose => 1.6, Sound.Thunder => .68, Sound.ChainWarning => .62, Sound.Alert => .35, _ => .35 };
        var data = new byte[(int)(len * Rate) * 2]; double noise = 0;
        for (int i = 0; i < data.Length / 2; i++)
        {
            double t = i / (double)Rate, raw = noiseSource.NextDouble() * 2 - 1;
            noise = noise * .79 + raw * .21;
            double Tone(double hz, double decay) => Sin(Tau * t * hz) * Exp(-decay * t);
            double Bell(double hz, double wait, double decay)
            {
                double at = t - wait;
                return at < 0 ? 0 : Sin(Tau * at * hz) * Exp(-decay * at);
            }
            double Gong(double hz) => Tone(hz, 2) + .43 * Tone(hz * 2.44, 3.7) + .32 * Tone(hz * 3.82, 4.7) + .21 * Tone(hz * 5.51, 7) + .14 * Tone(hz * 1.027, 2.1);
            double Hit(double hz) => Sin(Tau * (hz * t + 2 * (1 - Exp(-62 * t)))) * Exp(-19 * t);
            double a = pitch > 0 ? Tone(pitch, 2.3) + .31 * Tone(pitch * 2, 4) + .14 * Tone(pitch * 3, 5) + noise * Exp(-42 * t) :
              counter > 0 ? CounterSounds.Sample(id, t, raw, noise) :
              weapon > 0 ? CombatSounds.Sample(id, t, raw, noise) : id switch
              {
                  Sound.Air => noise * Sin(PI * t / len) * 1.24,
                  Sound.Dash => noise * Exp(-6 * t) * 2 + Tone(153 + 215 * t, 11) * .22,
                  Sound.Hit => Hit(86) + .48 * Gong(257) * Exp(-12 * t) + raw * Exp(-47 * t),
                  Sound.Parry => .46 * Hit(108) + .68 * Gong(425) + .43 * Tone(213, 1.18)
                      + .23 * Tone(216, 1.35) + .3 * Tone(1739, 17) + raw * Exp(-68 * t),
                  Sound.Ding => Gong(360) + Hit(95),
                  Sound.Toll => Gong(102) + Gong(207) * .5 + Hit(57),
                  Sound.Crack => Hit(67) + noise * 3.8 * Exp(-12 * t) + Tone(122, 15),
                  Sound.Thunder => noise * 2 * Exp(-4 * t) + raw * Exp(-22 * t) + Hit(42),
                  Sound.Hurt => Hit(48) + noise * 2 * Exp(-12 * t),
                  Sound.Guard => Gong(529) * Exp(-14 * t),
                  Sound.Alert => Tone(416 + t * 140, 8) * .41 + Tone(881, 12) * .3,
                  // Two rising bronze ticks: the opening hit has landed and
                  // the committed return strike is still on its way.
                  Sound.ChainWarning => .56 * Bell(1046.5, 0, 34) + .42 * Bell(1568, 0, 46) + .68 * Bell(1318.5, .125, 19) + .36 * Bell(2093, .125, 30) + .28 * Bell(659.25, .125, 10),
                  Sound.Victory => Gong(293.66) + .6 * Gong(440),
                  Sound.Lose => Gong(73.42) + Tone(109, 4),
                  Sound.Stab => noise * 2.3 * Exp(-11 * t) + Hit(54),
                  _ => Tone(668, 14) + .5 * Tone(999, 17)
              };
            double wave = counter > 0 || weapon > 0 ? Tanh(a * .56) : Clamp(a * .46, -1, 1);
            short v = (short)(wave * Min(1, t * 720) * Min(1, (len - t) * 38) * 29000);
            data[2 * i] = (byte)v; data[2 * i + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
    }
    void Play(AudioStreamWav wav, float db, float rate, float duck = 14)
    {
        if (Muted) return;
        int i = index++ % voices.Length;
        gains[i] = (db, duck);
        var p = voices[i];
        p.Stream = wav; p.VolumeDb = db - focus * duck; p.PitchScale = rate; p.Play();
    }
    public void Trigger(Sound s)
    {
        if (ArtSounds.Level(s) < 0) { Play(clips[s], ArtSounds.Level(s), 1, 17); return; }
        if (CombatSounds.Length(s) > 0)
        {
            float rate = s is Sound.Cut or Sound.Backhand or Sound.Slam or Sound.Hammer
                ? .967f + .066f * combat.NextSingle() : 1;
            Play(clips[s], CombatSounds.Level(s), rate, 12);
            return;
        }
        ulong tick = Time.GetTicksMsec();
        if (s is Sound.Hit or Sound.Alert) { if (tick - last < 85) return; last = tick; }
        if (CounterSounds.Length(s) > 0)
        {
            float level = s switch { Sound.ChainPull => -9, Sound.Rebound => -8, Sound.SwordFall => -6, _ => -4 };
            Play(clips[s], level, .985f + .03f * rng.NextSingle(), 0);
            return;
        }
        float duck = s is Sound.Parry or Sound.Alert or Sound.ChainWarning or Sound.Select ? 0 : 7;
        Play(clips[s], s switch { Sound.Alert => -11, Sound.ChainWarning => -8, _ => -6 },
            s == Sound.ChainWarning ? 1 : .961f + .08f * rng.NextSingle(), duck);
    }
    static readonly int[] Notes = { 0, 3, 5, 4, 2, 0, 3, 1, 0, 2, 3, 5, 4, 3, 1, 2 };
    public void Tick(float dt, bool boss, bool mute, float intensity, bool charge)
    {
        if (mute && !Muted) foreach (var player in voices) player.Stop();
        Muted = mute;
        charge &= !mute;
        if (charge && !held) charging.Play();
        if (!charge && held) charging.Stop();
        held = charge;
        // Keep the bell on pitch. Fade the accompaniment and other active
        // effects behind it, including notes that began before the parry.
        if (focus != intensity)
        {
            focus = Mathf.MoveToward(focus, intensity, dt * 18);
            for (int i = 0; i < voices.Length; i++)
                if (voices[i].Playing) voices[i].VolumeDb = gains[i].db - focus * gains[i].duck;
        }
        timer -= dt * (1 - .8f * focus);
        if (timer > 0 || dt <= 0) return;
        int step = note++ % Notes.Length;
        timer = (boss ? .37f : .56f) * (step % 4 == 3 ? 2 : 1);
        Play(strings[Notes[step]], -19, step % 4 == 0 ? .5f : 1f);
        if (step % 4 == 0) Play(strings[0], -20, .501f);
    }
}

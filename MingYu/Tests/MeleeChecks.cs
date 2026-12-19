using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

// Fixed-step tests cover physical contact, cues and cancellation. The movie
// tour separately checks the public training shortcuts and their formations.
static partial class WeaponChecks
{
    const float Dt = 1f / 60;
    static readonly Command Idle = new(Vector2.Zero, new(4, 0));
    sealed class Trial
    {
        public readonly Battle B = new(214);
        public Fighter H => B.Player;
        public readonly List<Sound> Audio = new();
        public readonly List<Notice> Fx = new();
        public readonly List<Vector2> Kicks = new();
        public int Stops;
        public Trial()
        {
            B.Begin(Rooms.Finale);
            B.Doors.Clear(); B.Wave = B.Waves;
            H.Pos = Vector2.Zero;
            B.Audio = Audio.Add; B.Effects = Fx.Add; B.Impulse = Kicks.Add;
            Add(Role.Blade, new(10, 6)); // keep the room open for whiffs
        }
        public Mob Add(Role role, Vector2 pos, bool mark = false)
        {
            var e = new Mob(role, pos, B.Foes.Count + 1) { SpawnTime = 0, Stagger = 30,
                Face = -pos.Normalized(), Mark = mark ? 4 : 0 };
            B.Foes.Add(e);
            return e;
        }
        public void Step(Command cmd, int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                bool running = B.Stop <= 0;
                B.Step(Dt, cmd);
                if (running && B.Stop > 0) Stops++;
            }
        }
    }

    static void Swings(Action<bool, string> expect)
    {
        var t = new Trial();
        var enemy = t.Add(Role.Blade, new(1.86f, 0));
        var sweep = Idle with { Swing = true };
        t.Step(sweep, 52);
        var trails = t.Fx.Where(f => f.Kind == Effect.SweepHit).ToArray();
        expect(enemy.Life == 34 && enemy.Mark > 0 && trails.Length == 2 &&
            trails[0].To.Y > .6f && trails[1].To.Y < -.6f && enemy.Pos.X < 2.64f,
            "sweep and return deal 86 + 100, throw opposite ways and keep the victim in reach");
        expect(t.Audio.Take(4).SequenceEqual([Sound.SwingOut, Sound.Cut, Sound.SwingBack, Sound.Backhand]) &&
            t.Kicks.Count == 2 && t.Stops == 2, "two distinct cuts, one accent and camera kick per stroke");
        t.Step(Idle, 15);
        expect(!enemy.Alive && t.H.Energy == 1 && t.H.Combo == 3 && t.Stops == 3 &&
            t.Fx.Single(x => x.Kind == Effect.Fracture).At == new Vector2(1.64f, 0) &&
            t.Fx.Where(x => x.Kind == Effect.Damage).Select(x => x.Text).SequenceEqual(["86","100","144"]),
            "three-hit chain ends in one 144 slam and one energy");
        t = new();
        for (int i = 0; i < 10; i++) t.Add(Role.Blade, Vector2.FromAngle(-1.61f + i * .357f) * 2.83f);
        t.Step(sweep); t.Step(Idle, 24);
        var hits = t.Fx.Where(n => n.Kind == Effect.Damage).ToArray();
        expect(hits.Length == 10 && hits.All(n => n.StrikeId != 0 && n.StrikeId == hits[0].StrikeId && n.Text == "86")
            && t.Stops == 1 && t.Kicks.Count == 1 && t.Audio.Count(s => s == Sound.Cut) == 1, "ten victims share one sweep stop and one damage group");
        t = new(); t.Step(sweep); t.Step(Idle, 29);
        expect(t.Audio.SequenceEqual([Sound.SwingOut]) && t.Stops == 0 && t.Kicks.Count == 0 && t.H.Combo == 0,
            "empty sweep has no hit sound, camera kick or stop");
        t = new(); enemy = t.Add(Role.Blade, new(2, 0));
        t.Step(sweep, 3); t.Step(Idle with { GuardPressed = true }); t.Step(Idle, 8);
        expect(t.H.Action == Move.Guard && t.H.Guard.Perfect && enemy.Life == enemy.Health && t.Stops == 0,
            "tap F during the wind-up cancels the swing cleanly");
    }

    static void Charge(Action<bool, string> expect)
    {
        var held = Idle with { Held = true };
        var release = Idle with { Release = true };
        var t = new Trial();
        var king = t.Add(Role.King, new(2.5f, 0), true);
        var pike = t.Add(Role.Pike, new(1.68f, 1.08f));
        t.H.Gifts.Add(Gift.Hammer);
        t.Step(held, 42);
        bool almost = !t.H.Full && !t.Audio.Contains(Sound.ChargeReady);
        t.Step(held); t.Step(held, 100);
        expect(almost && t.H.Full && t.H.ChargePower == 1 && t.Audio.SequenceEqual([Sound.ChargeReady]),
            "one full-charge chime at 700ms, no retrigger on a long hold");
        t.Step(release); t.Step(Idle, 13);
        bool before = king.Life == king.Health && t.B.Stop == 0 && AttackPose.Slam(t.H).Lift > .64f;
        t.Step(Idle);
        var pose = AttackPose.Slam(t.H);
        expect(before && t.B.Stop == .078f && Mathf.IsEqualApprox(pose.Lift, .64f) &&
            Mathf.IsEqualApprox(pose.Reach, 1.64f) && pose.Jump == 0 &&
            t.Fx.Single(n => n.Kind == Effect.Fracture).Marked && t.Audio.Last() == Sound.HammerFull,
            "charged bell lands, ground breaks and five-tick stop begins on the damage frame");
        expect(king.Life == king.Health - 360 && king.Stance == 88 && pike.Life == pike.Health - 240 &&
            pike.Stagger > .49f && t.H.Energy == 1 && t.Kicks.Count == 1,
            "full heavy keeps the hammer bonus, stance damage, pike interrupt and one energy");
        double clock = t.B.WorldClock;
        t.Step(Idle, 5);
        expect(t.B.Stop == 0 && t.B.WorldClock == clock && AttackPose.Slam(t.H) == pose,
            "heavy hit stop holds the weapon, fracture and world for five ticks");
        t = new(); var target = t.Add(Role.Pike, new(2, 0));
        t.Step(held, 12); t.Step(release); t.Step(Idle, 14);
        expect(target.Health - target.Life == 154 && t.H.Energy == 0 && t.B.Stop is > 0 and < .05f &&
            t.Audio.SequenceEqual([Sound.Throw, Sound.Hammer]), "short release uses scaled damage and a lighter stop");
        t = new(); t.Step(held, 21); t.Step(Idle with { GuardPressed = true }); t.Step(Idle, 11);
        expect(t.H.Action == Move.Guard && t.H.Guard.Perfect && t.Audio.Count == 0 && t.Stops == 0,
            "guard interrupts a partial charge without a false ready cue or hammer hit");
        t = new(); t.Step(held, 52); t.Step(release); t.Step(Idle, 36);
        expect(t.H.Energy == 0 && t.Stops == 0 && t.Kicks.Count == 0 && t.Fx.Count(f => f.Kind == Effect.Fracture) == 1,
            "a missed heavy cracks the ground once without a hit reward");
    }

    public static void Run(Action<bool, string> expect)
    {
        Swings(expect);
        Charge(expect);
        Inhale(expect);
        Waves(expect);
        Formations(expect);
    }
}

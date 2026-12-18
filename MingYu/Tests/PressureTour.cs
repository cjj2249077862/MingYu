using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// A separate, real-time rendering stress test. Fixed-size enemy groups are
// replenished after kills. It deliberately bypasses the story's live cap.
// Do not use --fixed-fps or the movie writer for this measurement.
public partial class Main
{
    PressureTour pressure;

    sealed class PressureTour
    {
        readonly Main game;
        readonly int seconds, warm, rounds;
        readonly List<double> frameTimes = new(9000);
        ulong start, last;
        int phase, serial, tick, attacks, pulls, punches, tolls;
        bool sampling;
        int Count => (phase % 3 + 1) * 10;

        public PressureTour(Main host, bool quick)
        {
            game = host;
            seconds = quick ? 6 : 60;
            warm = quick ? 2 : 15;
            rounds = quick ? 1 : 3;
            Reset();
        }

        void Reset()
        {
            game.Begin(Rooms.Stairs, practice: true, fresh: true);
            var b = game.Fight;
            b.Doors.Clear();
            b.Wave = b.Assault.Number = b.Waves;
            b.Assault.InWave = Rooms.Groups(Rooms.Stairs, false)[^1].Length;
            b.Assault.Sent = b.Assault.Total;
            for (int j = 0; j < 5; j++) b.Player.Arts.Learn(Art.Soul);
            tick = serial = attacks = pulls = punches = tolls = 0;
            start = last = 0;
            frameTimes.Clear();
            sampling = false;
            Refill(b);
        }

        void Refill(Battle b)
        {
            while (b.Foes.Count < Count)
            {
                int id = ++serial;
                Role kind = (id % 10) switch { 1 or 6 => Role.Pike, 3 => Role.Caster, _ => Role.Blade };
                Vector2 p = Vector2.FromAngle(id * 2.4f) * (6.3f + id % 5 * .5f);
                b.Foes.Add(new(kind, p, id) { SpawnTime = .26f });
            }
        }

        public void Step(float dt)
        {
            var b = game.Fight;
            var hero = b.Player;
            int t = tick++ % 480;
            Vector2 forward = Vector2.FromAngle(t * Mathf.Tau / 480);
            Vector2 motion = (forward * 2.1f - hero.Pos).LimitLength();
            Vector2 aim = b.Foes.MinBy(e => e.Pos.DistanceSquaredTo(hero.Pos)).Pos;
            bool pull = t < 38 && hero.CoolQ <= 0;
            bool punch = t is >= 86 and <= 146 && hero.CoolE <= 0;
            bool toll = t >= 244 && hero.Energy == 4;
            var cmd = new Command(motion, pull ? hero.Pos + forward * 2.4f : aim, Swing: true,
                Q: pull, E: punch, R: toll);
            int previous = hero.StrikeId;
            b.Step(dt, cmd);
            if (sampling && previous != hero.StrikeId)
            {
                attacks++;
                if (hero.Action == Move.Pull) pulls++;
                if (hero.Action == Move.Punch) punches++;
                if (hero.Action == Move.Ultimate) tolls++;
            }
            Refill(b);
        }

        public bool Measure()
        {
            ulong now = Godot.Time.GetTicksUsec();
            if (start == 0) { last = start = now; return false; }
            double elapsed = (now - start) * .000001;
            if (!sampling)
            {
                if (elapsed < warm) return false;
                sampling = true;
                last = start = now;
                GD.Print($"BENCH start count={Count} repeat={phase / 3 + 1} window={game.GetWindow().Size} maxfps={Engine.MaxFps} warm={warm}");
                return false;
            }
            frameTimes.Add((now - last) * .001);
            last = now;
            if (elapsed < seconds) return false;
            frameTimes.Sort();
            double p95 = frameTimes[(int)Math.Ceiling(frameTimes.Count * .95) - 1];
            int slow = frameTimes.Count(f => f > 50);
            GD.Print($"BENCH result count={Count} repeat={phase / 3 + 1} seconds={elapsed:F2} fps={frameTimes.Count / elapsed:F2} p95={p95:F2} max={frameTimes[^1]:F2} over50={slow} actions={attacks} Q={pulls} E={punches} R={tolls}");
            if (attacks == 0 || seconds >= 60 && Math.Min(Math.Min(pulls, punches), tolls) == 0)
            {
                GD.PrintErr("BENCH FAIL Missing live attacks");
                game.GetTree().Quit(1);
                return true;
            }
            if (++phase < rounds * 3) { Reset(); return false; }
            GD.Print("BENCH PASS");
            return true;
        }
    }
}

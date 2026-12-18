using Godot;
using System;
using System.Linq;

static partial class WeaponChecks
{
    static void Pull(Action<bool, string> expect)
    {
        var t = new Trial();
        var aim = Idle.Cursor;
        var pike = t.Add(Role.Pike, aim);
        var mob = Enumerable.Range(0, 7).Select(i => t.Add(i == 1 ? Role.Caster : Role.Blade,
            aim + Vector2.FromAngle(i * .89f) * (1.25f + .19f * i))).ToArray();
        t.Step(Idle with { Q = true }); t.Step(Idle, 9);
        var links = t.Fx.Where(n => n.Kind == Effect.Tether).ToArray();
        expect(links.Length == 6 && links.Select(n => n.TargetId).SequenceEqual(mob.Take(6).Select(e => e.Id))
            && links.All(n => n.At == aim) && pike.Kick == Vector2.Zero && mob[6].Kick == Vector2.Zero,
            "Q attaches only to the nearest six light enemies, never the pike or seventh target");
        expect(mob.Take(6).All(e => e.Kick.Dot(aim - e.Pos) > 0) && mob.Append(pike).All(e => e.Health - e.Life == 30) &&
            t.Kicks.Count == 1 && t.Stops == 0 && t.Audio.SequenceEqual([Sound.Snare, Sound.Clasp]),
            "Q pulls toward the cursor, keeps 30 damage and produces one clasp without hit stop");
        t.Step(Idle with { Q = true }, 22);
        expect(t.Fx.Count(n => n.Kind == Effect.Tether) == 6 && t.H.CoolQ > 5 && t.H.Combo == 8,
            "repeated Q cannot create extra chains or hits during cooldown");
        t = new(); t.Step(Idle with { Q = true }); t.Step(Idle, 19);
        expect(t.Audio.SequenceEqual([Sound.Snare]) && t.Kicks.Count == 0 && t.Fx.All(f => f.Kind != Effect.Tether),
            "empty Q throws the bell without phantom chains or a clasp");
    }

    static void Waves(Action<bool, string> expect)
    {
        foreach (bool big in new[] { false, true })
        {
            var t = new Trial();
            t.H.Energy = big ? 4 : 0;
            var plain = t.Add(Role.Elite, new(1.51f, 0));
            var marked = t.Add(Role.Elite, new(2.86f, 0), true);
            var more = t.Add(Role.Elite, new(3.53f, 1.54f), true);
            t.Step(Idle with { E = !big, R = big });
            t.Step(Idle, big ? 20 : 11);
            bool winding = !t.H.Connected && t.Fx.Count == 0 && t.Stops == 0;
            t.Step(Idle);
            var contact = AttackPose.Strike(t.H);
            var wave = t.Fx.Single(f => f.Kind is Effect.Toll or Effect.Resonance);
            expect(winding && t.H.Connected && wave.At == t.H.Impact && wave.Radius == (big ? 7 : 3.5f)
                && Math.Abs(contact.Reach - .87f) < .00001f && contact.Punch > .9999f,
                $"big={big} fist and wave share the original bell contact");
            t.Step(Idle, 50);
            int baseHit = big ? 312 : 120;
            expect(plain.Health - plain.Life == baseHit && marked.Health - marked.Life == baseHit * 2 &&
                more.Health - more.Life == baseHit * 2 && marked.Mark == 0 && more.Mark == 0 && t.H.Energy == (big ? 0 : 1),
                $"big={big} keeps damage, consumes marks and awards energy once");
            expect(t.Fx.Count(n => n.Kind == Effect.Detonate) == 2 && t.Fx.Count(n => n.Kind == Effect.Burst) == 1 &&
                t.Audio.Count(s => s == Sound.MarkBurst) == 1 && t.Audio.Count(s => s == (big ? Sound.Avalanche : Sound.PulseHit)) == 1 &&
                t.Stops == 1 && t.Kicks.Count == 1 && !t.Fx.Any(n => n.Kind is Effect.CounterHit or Effect.Rebound),
                $"big={big} ordinary wave, late gold targets share a single burst accent and stop");
        }
        var trial = new Trial();
        trial.H.Energy = 4;
        trial.H.Gifts.AddRange([Gift.Wide, Gift.Choir]);
        trial.H.CoolQ = 5;
        for (int i = 0; i < 4; i++) trial.Add(Role.Blade, new(8.74f, i - 1.5f), true);
        trial.Step(Idle with { R = true }); trial.Step(Idle, 60);
        expect(trial.B.Kills == 4 && trial.H.CoolQ == 0 && trial.Stops == 1 &&
            trial.Fx.Single(n => n.Kind == Effect.Toll).Radius == 8.75f, "wide R matches the 8.75m wave, four marks reset Q");
        trial = new();
        trial.Step(Idle with { E = true }); trial.Step(Idle, 35);
        expect(trial.Stops == 0 && trial.H.Energy == 0 && trial.Audio.SequenceEqual([Sound.Ding]) &&
            trial.Fx.Count(n => n.Kind == Effect.Resonance) == 1, "missed E rings only at the bell");
        trial = new(); trial.H.Gifts.AddRange([Gift.Echo, Gift.Return]);
        var target = trial.Add(Role.Elite, new(2.4f, 0), true);
        trial.Step(Idle with { E = true }); trial.Step(Idle, 65);
        expect(target.Health - target.Life == 300 && target.Mark > 0 && trial.Stops == 1 &&
            trial.Fx.Count(n => n.Kind == Effect.Detonate) == 1 && trial.Audio.Count(s => s == Sound.MarkBurst) == 1,
            "echo restores the mark, never repeats detonation, camera kick or hit stop");
    }

    static void Formations(Action<bool, string> expect)
    {
        foreach (var (id, count) in new[] { (CrowdDrill.Melee, 3), (CrowdDrill.Gather, 7), (CrowdDrill.Toll, 12) })
        {
            var b = new Battle(432);
            b.Begin(Rooms.Siege, training: true);
            b.ArrangeCrowd(id);
            for (int i = 0; i < 29; i++) b.Step(Dt, Idle);
            expect(b.Formation == id && b.Waves == 1 && b.Foes.Count == count && b.Player.Energy == 4 &&
                b.Foes.All(e => e.Life == e.Health && e.Mark == 0), $"{id} practice has {count} ordinary opponents");
        }
        var normal = new Battle(432);
        normal.Begin(Rooms.Siege); normal.ArrangeCrowd(CrowdDrill.Toll);
        expect(normal.Formation == CrowdDrill.Waves && normal.Waves == 4 && normal.Doors.Count == 6 &&
            normal.Player.Energy == 0, "training presets cannot affect the four-wave campaign");
    }
}

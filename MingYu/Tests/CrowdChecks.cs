using Godot;
using System;
using System.Linq;

static partial class WeaponChecks
{
    static void Inhale(Action<bool, string> expect)
    {
        var t = new Trial();
        t.H.Energy = 4;
        var blade = t.Add(Role.Blade, new(2.4f, 0));
        var outer = t.Add(Role.Blade, new(6.2f, .4f));
        var caster = t.Add(Role.Caster, new(3.8f, 1.1f));
        var pike = t.Add(Role.Pike, new(4.2f, -.4f));
        var elite = t.Add(Role.Elite, new(0, 5.5f));
        var far = t.Add(Role.Blade, new(8.5f, 0));
        foreach (var e in new[] { blade, outer, caster }) e.Stagger = 0;
        t.Step(Idle with { R = true }); t.Step(Idle, 18);
        bool holding = t.H.Action == Move.Ultimate && !t.H.Connected && t.H.Energy == 0;
        bool lightPulled = Math.Abs(blade.Pos.Length() - t.B.InhaleRing(blade)) < .03f &&
            Math.Abs(caster.Pos.Length() - t.B.InhaleRing(caster)) < .03f &&
            Math.Abs(outer.Pos.Length() - t.B.InhaleRing(outer)) < .03f &&
            t.B.IsInhaled(blade) && t.B.IsInhaled(caster) && t.B.IsInhaled(outer);
        bool heavyUntouched = pike.Pos.DistanceTo(new Vector2(4.2f, -.4f)) < .06f && pike.Pos.Length() >= 4.2f &&
            pike.Kick == Vector2.Zero && elite.Pos == new Vector2(0, 5.5f) &&
            !t.B.IsInhaled(pike) && !t.B.IsInhaled(elite) && far.Pos.DistanceTo(new Vector2(8.5f, 0)) < .02f;
        bool noDamageYet = t.B.Foes.All(e => e.Life == e.Health) && t.Stops == 0 && t.Kicks.Count == 0 &&
            t.Audio.SequenceEqual([Sound.Inhale]);
        expect(holding && lightPulled && blade.Stagger > 0 && caster.Stagger > 0 && heavyUntouched && noDamageYet,
            "R wind-up inhales every light enemy within its reach to the bell; pike, elite and outside light stay put; no early damage");
        t.Step(Idle, 50);
        expect(!blade.Alive && !outer.Alive && !caster.Alive && far.Alive &&
            pike.Health - pike.Life == 312 && elite.Health - elite.Life == 312 && t.B.Kills == 3 &&
            t.Stops == 1 && t.Kicks.Count == 2 && t.Fx.Any(n => n.Kind == Effect.Toll) && t.H.Energy == 0,
            "R releases once for 312, kills the inhaled light trio, leaves the outside blade and keeps one hit stop plus one release and one impact kick");

        // Thunder gift: the old Q-triggered lightning now answers R's inhale
        // on the final blast radius without adding hit stop or a second wave.
        t = new Trial(); t.H.Energy = 4; t.H.Gifts.Add(Gift.Magnet);
        var struck = t.Add(Role.Elite, new(3.2f, 0));
        var outside = t.Add(Role.Elite, new(10.2f, 0));
        t.Step(Idle with { R = true }); t.Step(Idle, 8);
        expect(struck.Health - struck.Life == 90 && outside.Life == outside.Health && t.Stops == 0 && t.H.Combo == 0 &&
            t.Fx.Count(n => n.Kind == Effect.Ring) == 1,
            "牵星雷击 follows R's inhale over its full radius, does not hit outside it and adds no stop or combo");
        t.Step(Idle, 55);
        expect(struck.Health - struck.Life == 402 && outside.Life == outside.Health && t.Stops == 1,
            "牵星 lightning then yields to the ordinary 312 ultimate and its single impact stop");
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
                t.Stops == 1 && t.Kicks.Count == (big ? 2 : 1) && !t.Fx.Any(n => n.Kind is Effect.CounterHit or Effect.Rebound),
                $"big={big} ordinary wave, late gold targets share a single burst accent and stop; R adds one contact kick");
        }
        var trial = new Trial();
        trial.H.Energy = 4;
        trial.H.Gifts.AddRange([Gift.Wide, Gift.Choir]);
        trial.H.CoolE = 4;
        for (int i = 0; i < 4; i++) trial.Add(Role.Blade, new(8.74f, i - 1.5f), true);
        trial.Step(Idle with { R = true }); trial.Step(Idle, 60);
        expect(trial.B.Kills == 4 && trial.H.CoolE == 0 && trial.Stops == 1 &&
            trial.Fx.Single(n => n.Kind == Effect.Toll).Radius == 8.75f, "wide R matches the 8.75m wave and inhales its outer marked victims; four marks reset E");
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

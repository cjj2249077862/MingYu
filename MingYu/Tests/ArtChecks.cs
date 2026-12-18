using System;
using System.Linq;
using Godot;

static partial class WeaponChecks
{
    static void Satellites(Action<bool, string> expect)
    {
        Trial t = Learn(Art.Orbit, 1);
        var king = t.Add(Role.King, new(OrbitState.Radius, 0));
        t.Step(Idle, 20);
        expect(t.B.Orbit.Count == 1 && t.B.Orbit.Contacts == 1 && king.Health - king.Life == 112 &&
            t.H.Combo == 0 && t.H.Energy == 0 && t.Stops == 0 && t.Kicks.Count == 0 && king.Stance == 100,
            "Orbit I: prolonged contact hits once with no stop, camera shake, combo or energy");
        t.Step(Idle, 65);
        expect(t.B.Orbit.Contacts == 2 && king.Health - king.Life == 224,
            "Orbit I: the next revolution can hit the same opponent");
        t = Learn(Art.Orbit, 2);
        t.Add(Role.Pike, new(OrbitState.Radius, 0));
        t.Add(Role.Pike, new(-OrbitState.Radius, 0));
        t.Step(Idle);
        var orbit = t.B.Orbit;
        expect(orbit.Count == 2 && orbit.Contacts == 2 && (orbit.Points[0] + orbit.Points[1]).Length() < .0001f,
            "Orbit II: opposite bells are separate contacts");
        foreach (int rank in new[] { 3, 4, 5 })
        {
            t = Learn(Art.Orbit, rank);
            king = t.Add(Role.King, new(1.9f, 0));
            t.Step(Idle, 104);
            orbit = t.B.Orbit;
            int tides = t.Fx.Count(x => x.Kind == Effect.Tide);
            expect(tides == orbit.Contacts / 3 && tides > 0 && king.Health - king.Life == orbit.Contacts * 112 + tides * 117 &&
                king.Mark > 0 && t.Stops == 0 && t.H.Energy == 0 &&
                t.Fx.Where(x => x.Kind == Effect.Tide).All(x => x.Radius == (rank == 5 ? 3.22f : 2.3f)),
                $"Orbit {rank}: third contact creates one marking tide with the correct radius");
            int normal = rank == 5 ? 3 : 2;
            t.Step(Idle with { Dodge = true, MoveDir = Vector2.Up });
            bool bonus = orbit.Count == normal + (rank >= 4 ? 1 : 0);
            t.Step(Idle, 122);
            expect(bonus && orbit.Count == normal && orbit.Rush == 0,
                $"Orbit {rank}: dash only adds a temporary satellite from rank four");
        }
        t.B.Begin(3);
        expect(orbit.Count == 0 && orbit.Contacts == 0 && orbit.Flash.All(f => f == 0),
            "Orbit resets per-room contacts, trails and rush");
    }

    static void HeavyArts(Action<bool, string> expect)
    {
        var held = Idle with { Held = true };
        var release = Idle with { Release = true };
        foreach (int rank in Enumerable.Range(1, 5))
        {
            var t = Learn(Art.Mountain, rank);
            var king = t.Add(Role.King, new(2.35f, 0));
            var pike = t.Add(Role.Pike, new(6.52f, 0));
            var blade = t.Add(Role.Blade, new(1.64f, 6.2f));
            t.Step(held, 45);
            float size = MountainState.Scale(t.H);
            t.Step(release); t.Step(Idle, 13);
            bool pulls = blade.Pos.Y < 5;
            t.Step(Idle);
            expect(king.Health - king.Life == 320 && king.Stance == 88 && t.B.Stop == .078f &&
                (pike.Life < pike.Health) == (rank >= 3) && pulls == (rank >= 4) && (size >= 2) == (rank >= 3),
                $"Mountain {rank}: radius, scale and light pull thresholds, unchanged first stop");
            t.Step(Idle, 80);
            expect(king.Health - king.Life == 320 + (rank >= 2 ? 174 : 0) + (rank == 5 ? 326 : 0) &&
                king.Stance == 88 && t.H.Energy == 1 && t.Stops == 1 && t.Kicks.Count == 1 &&
                t.Fx.Count(n => n.Kind == Effect.Quake) == (rank >= 2 ? 1 : 0) &&
                t.Fx.Count(n => n.Kind == Effect.Descent) == (rank == 5 ? 1 : 0) && t.B.Mountain.Rank == 0,
                $"Mountain {rank}: one aftershock from II, one skyfall at V, no extra stop or stance");
        }
        Trial a = Learn(Art.Mountain, 5);
        var target = a.Add(Role.King, new(1.9f, 0));
        a.Step(held, 12); a.Step(release); a.Step(Idle, 90);
        expect(target.Health - target.Life == 154 && target.Stance == 100 && a.H.Energy == 0 &&
            a.Fx.All(n => n.Kind is not (Effect.Quake or Effect.Descent or Effect.Vortex)),
            "Mountain V: partial release still uses original scaled hit");
        a = Learn(Art.Mountain, 5);
        target = a.Add(Role.King, new(1.9f, 0));
        a.Step(Idle with { Swing = true }, 52); a.Step(Idle, 90);
        expect(target.Health - target.Life == 86 + 100 + 144 && a.Stops == 3 &&
            a.Fx.All(n => n.Kind is not (Effect.Quake or Effect.Descent or Effect.Vortex)),
            "Mountain V: normal finisher remains 144 with no charge bonuses");
        a = Learn(Art.Mountain, 5);
        a.B.Foes.Clear(); a.Add(Role.Blade, new(2, 0));
        a.Step(held, 50); a.Step(release); a.Step(Idle, 120);
        expect(a.B.Cleared && a.Fx.Count(n => n.Kind == Effect.Descent) == 1,
            "Final kill waits for the visible skyfall before opening rewards");
    }

    static void GuardWithArts(Action<bool, string> expect)
    {
        foreach (Art school in Disciplines.Schools)
        {
            var t = Learn(school, 5);
            var king = t.Add(Role.King, new(1.9f, 0), true);
            king.Stagger = 0; king.Intent = Intent.Strike; king.Attack = Strike.Cleave;
            king.Clock = .05f; king.Place = king.Pos; king.Aim = Vector2.Left; king.AttackDist = 5; king.Angle = 1;
            t.Step(Idle with { GuardPressed = true }); t.Step(Idle, 38);
            bool safe = t.B.SlowMotion.Rate == .2f && t.H.Counter > 0 && king.Stance == 70 && t.H.Life == 900;
            t.Step(Idle with { E = true }); t.Step(Idle, 8);
            bool stillSlow = t.B.SlowMotion.Rate == .2f && t.H.ReturnHit;
            t.Step(Idle);
            bool fullSpeed = t.B.SlowMotion.Rate == 1;
            t.Step(Idle, 12);
            expect(safe && stillSlow && fullSpeed && king.Health - king.Life == 240 && king.Stance == 50 &&
                t.H.Energy == 1 && t.B.Orbit.Contacts == 0 && t.B.LastChain == 0 && t.Audio.Last() == Sound.GoldShatter,
                $"{school} V: F and marked counter keep original 20%, contact tick, damage, stance and sound");
        }
    }

    static void Mixed(Action<bool, string> expect)
    {
        Trial t = Learn(Art.Orbit, 3);
        t.H.Arts.Learn(Art.Soul);
        t.H.Arts.Learn(Art.Soul);
        var king = t.Add(Role.King, new(2.24f, 0));
        var pike = t.Add(Role.Pike, new(5.03f, 0));
        for (int i = 0; i < 130 && king.Mark == 0; i++) t.Step(Idle);
        bool prepared = king.Mark > 0 && pike.Mark == 0 && t.H.Combo == 0;
        t.Step(Idle with { E = true }); t.Step(Idle, 65);
        expect(prepared && t.B.LastChain == 2 && t.H.Energy == 1 && pike.Health - pike.Life == 242 &&
            t.Fx.Any(n => n.Kind == Effect.Damage && n.Text == "240") && t.Stops == 1,
            "Orbit III + Soul II: passive marks prime E and carry it past the initial wave");

        t = Learn(Art.Mountain, 3);
        t.H.Arts.Learn(Art.Soul);
        t.H.Arts.Learn(Art.Soul);
        t.H.Gifts.Add(Gift.Hammer);
        king = t.Add(Role.King, new(2, 0), true);
        t.Step(Idle with { Held = true }, 45); t.Step(Idle with { Release = true }); t.Step(Idle, 56);
        prepared = king.Mark > 0 && king.Health - king.Life == 320 + 120 + 174;
        t.Step(Idle with { E = true }); t.Step(Idle, 65);
        expect(prepared && t.B.LastChain == 1 && t.H.Energy == 2 && king.Stance == 88 &&
            king.Health - king.Life == 320 + 120 + 174 + 240 + 134 && t.Stops == 2,
            "Mountain III + Soul II: Hammer re-marks for E, the aftershock cannot consume the mark");
    }

    public static void Arts(Action<bool, string> expect)
    {
        var arts = new Disciplines();
        foreach (var school in new[] { Art.Orbit, Art.Orbit, Art.Soul, Art.Mountain, Art.Soul }) arts.Learn(school);
        bool limited = false;
        try { arts.Learn(Art.Mountain); } catch (InvalidOperationException) { limited = true; }
        expect(limited && arts.Total == 5 && arts.Last == Art.Soul && arts[Art.Orbit] == 2 &&
            arts[Art.Soul] == 2 && arts[Art.Mountain] == 1, "Five shared ranks, mixed choices and no sixth upgrade");
        Souls(expect);
        Satellites(expect);
        HeavyArts(expect);
        GuardWithArts(expect);
        Mixed(expect);
    }
}

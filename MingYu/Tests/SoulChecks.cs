using System;
using System.Linq;
using Godot;

static partial class WeaponChecks
{
    static Trial Learn(Art a, int rank)
    {
        Trial t = new();
        for (int i = 0; i < rank; i++) t.H.Arts.Learn(a);
        return t;
    }

    static void Souls(Action<bool, string> expect)
    {
        var pulse = Idle with { E = true };
        Trial t = Learn(Art.Soul, 1);
        var seed = t.Add(Role.Blade, new(2.38f, 0), true);
        var neighbour = t.Add(Role.Pike, new(5, 0));
        var remote = t.Add(Role.Pike, new(7.57f, 0));
        t.Step(pulse); t.Step(Idle, 100);
        expect(!seed.Alive && t.B.LastChain == 1 && neighbour.Health - neighbour.Life == 108 &&
            remote.Health == remote.Life && t.H.Energy == 1 && t.Stops == 1 && t.Kicks.Count == 1,
            "Soul I: dead marked enemy still rings at impact, ordinary E rewards once");

        t = Learn(Art.Soul, 2);
        t.Add(Role.Blade, new(2.38f, 0), true);
        t.Add(Role.Pike, new(5, 0));
        remote = t.Add(Role.Pike, new(7.57f, 0));
        t.Step(pulse); t.Step(Idle, 100);
        expect(t.B.LastChain == 3 && t.Fx.Count(n => n.Kind == Effect.SoulRing) == 3 &&
            remote.Health - remote.Life == 242 && t.Fx.All(n => n.Kind != Effect.SoulFall) && t.H.Combo == 1,
            "Soul II: two unmarked targets beyond E relay exactly once each");

        t = Learn(Art.Soul, 3);
        var first = t.Add(Role.Pike, new(2.5f, 0), true);
        t.Add(Role.Blade, new(5.1f, 0));
        t.Step(pulse); t.Step(Idle, 100);
        expect(!first.Alive && t.B.LastChain == 2 && t.Fx.Count(n => n.Kind == Effect.SoulFall) == 2,
            "Soul III: death echo also fires when a later note kills an earlier host");

        t = Learn(Art.Soul, 4);
        for (int i = 0; i < 7; i++) t.Add(Role.Blade, Vector2.FromAngle(i * Mathf.Tau / 7) * 2.18f, true);
        var distant = t.B.Foes.First();
        t.H.Energy = 4;
        t.Step(Idle with { R = true }); t.Step(Idle, 155);
        expect(t.B.LastChain == 7 && t.Fx.Count(n => n.Kind == Effect.SoulFall) == 7 &&
            t.Fx.Count(n => n.Kind == Effect.Choir) == 1 && distant.Health - distant.Life == 162 &&
            t.Stops == 1 && t.H.Energy == 0 && t.H.Combo == 7,
            "Soul IV: seven lethal R seeds, one global fifth hit, no recursive attacks");
        foreach (bool marked in new[] { true, false })
        {
            t = Learn(Art.Soul, 5);
            var king = t.Add(Role.King, new(2, 0), marked);
            t.H.Gifts.Add(Gift.Echo);
            t.Step(pulse); t.Step(Idle, 120);
            expect(king.Health - king.Life == (marked ? 240 + 134 + 154 * 2 + 60 : 120 + 60) &&
                t.Fx.Count(n => n.Kind == Effect.SoulFall) == (marked ? 2 : 0) && king.Stance == 100 &&
                t.B.LastChain == (marked ? 1 : 0) && t.Stops == 1 && t.H.Energy == 1,
                $"Soul V: solo king mark={marked}, Echo cannot create a second chain");
        }

        t = Learn(Art.Soul, 5);
        t.Add(Role.King, new(2, 0), true);
        t.Step(pulse);
        for (int i = 0; i < 60 && t.B.LastChain == 0; i++) t.Step(Idle);
        bool pending = t.B.LastChain == 1;
        t.B.Begin(2);
        t.Fx.Clear(); t.Step(Idle, 60);
        expect(pending && t.B.LastChain == 0 && t.B.ChainTime == 0 && t.H.Arts[Art.Soul] == 5 &&
            t.Fx.All(n => n.Kind != Effect.SoulFall),
            "Room transition retains ranks and discards pending echoes");
    }
}

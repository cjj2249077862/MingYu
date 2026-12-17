using Godot;
using System;

// Offset zero is the first input tick after the red sector disappears.
static class ParryChecks
{
    const float Dt = 1f / 60;
    static readonly Vector2 Aim = new(2, 0);
    static Battle Ready(int windTicks, bool training = false)
    {
        var b = new Battle(29);
        b.Begin(Rooms.Finale, training: training);
        b.Doors.Clear();
        b.Wave = b.Waves;
        b.Player.Pos = Vector2.Zero;
        b.Foes.Add(new Mob(Role.King, Aim, 1) { SpawnTime = 0, Clock = 0 });
        b.Step(Dt, new(Vector2.Zero, Aim));
        for (int i = 0; i < 90 && b.Boss.Clock > windTicks * Dt + .00001f; i++)
            b.Step(Dt, new(Vector2.Zero, Aim));
        if (b.Boss.Intent != Intent.Wind) throw new Exception("Expected the first cleave");
        return b;
    }

    static Battle Tap(int offset, bool swinging = false, bool training = false)
    {
        const int before = 12;
        var b = Ready(before, training);
        for (int i = -before; i <= 13; i++)
            b.Step(Dt, new(Vector2.Zero, Aim, Swing: swinging && i >= -5, Guard: i == offset));
        return b;
    }

    static bool Perfect(Battle b) => b.Player.Life == 900 && b.Player.Counter > 0 && b.Boss.Stance == 70;

    static void CheckSignals(Action<bool, string> expect, Role role, Strike attack)
    {
        bool acceptsAll = true;
        bool floor = attack is Strike.Hex or Strike.Quake;
        for (int tick = 1; tick <= (floor ? 1 : 15); tick++)
        {
            var b = new Battle(3);
            b.Begin(Rooms.Finale);
            b.Doors.Clear();
            b.Wave = b.Waves;
            b.Player.Pos = Vector2.Zero;
            var e = new Mob(role, new(1.4f, 0), 1) { SpawnTime = 0, Clock = 0 };
            if (attack == Strike.Quake) e.Sequence = 1;
            if (attack == Strike.Follow) { e.Intent = Intent.Impact; e.Next = true; }
            b.Foes.Add(e);
            b.Step(Dt, new(Vector2.Zero, Aim));
            int cues = 0;
            for (int i = 0; i < 120 && e.Intent != Intent.Impact; i++)
            {
                bool tap = floor ? e.Clock <= .05f : b.ParryCue(e) && ++cues == tick;
                if (floor && b.ParryCue(e)) acceptsAll = false;
                b.Step(Dt, new(Vector2.Zero, Aim, Guard: tap));
            }
            acceptsAll &= e.Attack == attack && e.Intent == Intent.Impact;
            acceptsAll &= floor
                ? b.Player.Life == (attack == Strike.Hex ? 825 : 720) && b.Player.Counter == 0
                : cues == 15 && b.Player.Life == 900 && b.Player.Counter > 0 && b.Player.Energy == 1;
        }
        expect(acceptsAll, $"{role} {attack} " + (floor ? "no gold cue, cannot block" : "every gold cue tick can parry"));
    }

    static void CheckPractice(Action<bool, string> expect)
    {
        expect(Tap(-10, training: true).Player.Guard.Result == GuardResult.Early, "duel: one tick early");
        expect(Tap(-9, training: true).Player.Guard.Result == GuardResult.Perfect, "duel: first cue tick");
        expect(Tap(6, training: true).Player.Guard.Result == GuardResult.Late, "duel: one tick late");
        var b = Ready(30, true);
        for (int i = 0; i < 39; i++) b.Step(Dt, new(Vector2.Zero, Aim, Guard: true));
        expect(b.Player.Life == 855 && b.Player.Guard.Result == GuardResult.Block && b.Player.Stamina == 75,
            "duel: holding F never refreshes perfect");
        b = Ready(3, true);
        for (int i = 0; i < 11; i++) b.Step(Dt, new(Vector2.Zero, -Aim, Guard: i == 1));
        expect(b.Player.Life == 750 && b.Player.Guard.Result == GuardResult.Rear, "duel: back turned");
        b = Ready(14, true);
        for (int i = 0; i < 20; i++) b.Step(Dt, new(Vector2.Zero, Aim, Guard: i is 0 or 17));
        expect(b.Player.Life == 750 && b.Player.Guard.Result == GuardResult.Repeat, "duel: repeated tap during rearm");
    }

    public static void Run(Action<bool, string> expect)
    {
        expect(Perfect(Tap(-4)), "short F tap near the end of red");
        expect(Perfect(Tap(-1, true)), "F can interrupt a fresh normal swing");
        expect(Perfect(Tap(2)), "F two ticks after red");
        expect(Perfect(Tap(5)), "F on last contact tick");
        expect(Tap(6).Player.Life == 750, "no rollback once damage lands");

        var b = Ready(2);
        b.Stop = .04f;
        b.Step(Dt, new(Vector2.Zero, Aim, Guard: true));
        for (int i = 0; i < 18; i++) b.Step(Dt, new(Vector2.Zero, Aim));
        expect(Perfect(b), "tap survives hit stop");

        b = Ready(1);
        var keys = new Controls();
        using var down = new InputEventKey { Keycode = Key.F, PhysicalKeycode = Key.F, Pressed = true };
        using var up = new InputEventKey { Keycode = Key.F, PhysicalKeycode = Key.F, Pressed = false };
        keys.Read(down);
        keys.Read(up);
        b.Step(Dt, keys.Poll(Aim));
        for (int i = 0; i < 14; i++) b.Step(Dt, new(Vector2.Zero, Aim));
        expect(Perfect(b), "F press and release between simulation ticks");
        expect(!keys.Poll(Aim).GuardPressed, "only consume each F press once");
        keys.Read(down);
        keys.Reset();
        expect(!keys.Poll(Aim).GuardPressed, "reset clears unconsumed key");
        b = Ready(2);
        b.Stop = .04f;
        b.Step(Dt, new(Vector2.Zero, Aim, Guard: true));
        b.DiscardInput();
        for (int i = 0; i < 18; i++) b.Step(Dt, new(Vector2.Zero, Aim));
        expect(b.Player.Life == 750, "pause drops queued hit-stop tap");
        CheckPractice(expect);
        CheckSignals(expect, Role.King, Strike.Cleave);
        CheckSignals(expect, Role.King, Strike.Follow);
        CheckSignals(expect, Role.Blade, Strike.Slash);
        CheckSignals(expect, Role.Pike, Strike.Thrust);
        CheckSignals(expect, Role.Elite, Strike.Thrust);
        CheckSignals(expect, Role.Elite, Strike.Follow);
        CheckSignals(expect, Role.King, Strike.Quake);
        CheckSignals(expect, Role.Caster, Strike.Hex);
    }
}

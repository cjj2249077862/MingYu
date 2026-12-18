using System;
using Godot;

static class CounterTimeChecks
{
    const float Dt = 1f / 60;
    static readonly Vector2 Aim = new(5, 0);
    static readonly Command Idle = new(Vector2.Zero, Aim);

    static bool Near(float a, float b) => MathF.Abs(a - b) < .0001f;
    static void Advance(Battle b, int ticks)
    {
        for (int i = 0; i < ticks; i++) b.Step(Dt, Idle);
    }

    // Use real attack telegraphs and a one-tick F press, including on elites.
    static Battle Clash(Role kind = Role.King, float distance = 1.4f, bool early = false)
    {
        var b = new Battle(61);
        b.Begin(Rooms.Finale);
        b.Doors.Clear();
        b.Wave = b.Waves;
        b.Player.Pos = Vector2.Zero;
        var foe = new Mob(kind, new(distance, 0), 1) { SpawnTime = 0, Clock = 0 };
        b.Foes.Add(foe);
        for (int i = 0; i < 120; i++)
        {
            b.Step(Dt, Idle with { Guard = early || foe.Intent == Intent.Strike && foe.Clock == GuardState.Travel });
            if (foe.Intent == Intent.Impact) return b;
        }
        throw new Exception("Attack never landed");
    }

    static void AfterStop(Battle b)
    {
        for (int i = 0; b.Stop > 0 && i < 12; i++) b.Step(Dt, Idle);
        if (b.Stop > 0) throw new Exception("Hit stop did not end");
    }

    static void CheckTimeout(Action<bool, string> expect)
    {
        var b = Clash();
        var h = b.Player;
        expect(b.Stop > .09f && h.Counter > 0 && b.SlowMotion.Active, "perfect block arms slow motion during hit stop");
        AfterStop(b);
        var other = new Mob(Role.Pike, new(7, 1), 2) { SpawnTime = 0, Intent = Intent.Rest, Clock = 2 };
        b.Foes.Add(other);
        b.Doors.Add((new(-7, 0), Role.Blade));
        b.SpawnIn = 1;
        for (int i = 0; i < 30; i++) b.Step(Dt, new(Vector2.Down, Aim));
        expect(Near(other.Clock, 1.9f) && Near(b.SpawnIn, .9f) && Near(h.Pos.Y, 2.94f) && Near(h.Counter, .7f),
            "0.50s player time = 0.10s enemy and spawn time, full movement");
        Advance(b, 18);
        bool smooth = Near(b.SlowMotion.Rate, .2f);
        for (int i = 1; i <= 9; i++)
        {
            float previous = b.SlowMotion.Rate;
            b.Step(Dt, Idle);
            smooth &= b.SlowMotion.Rate > previous && (i == 9 || b.SlowMotion.Rate < 1);
        }
        expect(smooth && !b.SlowMotion.Active && Near(h.Counter, .25f), "idle 800ms hold + 150ms recovery, E still available");
        Advance(b, 16);
        expect(h.Counter == 0 && !b.SlowMotion.Active, "counter expires on the player clock");
    }

    static void CheckPunch(Action<bool, string> expect, int wait, bool miss = false)
    {
        var b = Clash(distance: miss ? 4.3f : 1.4f);
        AfterStop(b);
        Advance(b, wait);
        b.Player.CoolE = 3;
        int strikes = 0;
        float rateAtContact = 0;
        b.Audio = s => { if (s == Sound.Rebound) { strikes++; rateAtContact = b.SlowMotion.Rate; } };
        float rate = b.SlowMotion.Rate;
        b.Step(Dt, new(Vector2.Zero, miss ? -Aim : Aim, E: true));
        Advance(b, 8);
        bool pre = b.Player.ReturnHit && !b.Player.Connected && strikes == 0 && Near(b.SlowMotion.Rate, rate);
        b.Step(Dt, Idle);
        bool cut = b.Player.Connected && Near(b.Player.Age, .15f) && b.SlowMotion.Rate == 1 && rateAtContact == 1;
        Advance(b, 15);
        expect(pre && cut && strikes == 1 && b.Stop == 0 && b.Player.Energy == 1 &&
            b.Boss.Stance == (miss ? 70 : 50) && b.Boss.Life == b.Boss.Health - (miss ? 0 : 120),
            $"E at tick {wait}, miss={miss}: 150ms counter, speed restored on bell contact");
    }

    static void CheckFollow(Action<bool, string> expect)
    {
        var b = Clash(Role.Elite);
        var foe = b.Foes[0];
        AfterStop(b);
        Advance(b, 24);
        b.Step(Dt, Idle with { E = true });
        Advance(b, 9);
        bool released = !b.SlowMotion.Active && b.Player.Connected;
        AfterStop(b);
        int cues = 0;
        for (int i = 0; i < 90 && b.Stop <= 0; i++)
        {
            if (foe.Attack == Strike.Follow && b.ParryCue(foe)) cues++;
            b.Step(Dt, Idle with { Guard = cues == 13 });
        }
        expect(released && cues == 15 && b.Player.Life == 900 && b.Player.Energy == 2 &&
            b.SlowMotion.Active && b.Player.CoolE > 0 && b.Stop > 0, "elite follow-up can be parried after the first counter");
        AfterStop(b);
        b.Step(Dt, Idle with { E = true });
        Advance(b, 20);
        expect(!b.SlowMotion.Active && b.Player.ReturnHit && foe.Life == foe.Health - 240,
            "second counter overrides E cooldown and releases slow motion again");
    }

    static void CheckOverlap(Action<bool, string> expect)
    {
        var b = Clash();
        AfterStop(b);
        var pike = new Mob(Role.Pike, new(2.6f, 0), 2)
        {
            SpawnTime = 0, Intent = Intent.Strike, Attack = Strike.Thrust, Aim = Vector2.Left,
            Place = new(2.6f, 0), Clock = GuardState.Travel, AttackDist = 3.93f
        };
        b.Foes.Add(pike);
        int cues = 0;
        for (int i = 0; i < 36 && pike.Intent == Intent.Strike; i++)
        {
            if (b.ParryCue(pike)) cues++;
            b.Step(Dt, Idle with { Guard = cues == 1 });
        }
        expect(cues == 15 && b.Player.Energy == 2 && b.Player.Life == 900,
            "overlapping thrust keeps a 15-tick guard cue at 20% speed");
        AfterStop(b);
        Advance(b, 27);
        expect(!b.SlowMotion.Active, "parrying a grunt does not prolong the boss slowdown");
    }

    public static void Run(Action<bool, string> expect)
    {
        CheckTimeout(expect);
        CheckFollow(expect);
        CheckOverlap(expect);
        CheckPunch(expect, 24);
        CheckPunch(expect, 45);
        CheckPunch(expect, 52, true);
        foreach (var role in new[] { Role.Blade, Role.Pike, Role.Elite, Role.King })
        {
            var result = Clash(role);
            expect(result.Player.Counter > 0 && result.SlowMotion.Active == (role is Role.King or Role.Elite),
                $"{role} slow motion policy");
        }
        var b = Clash(early: true);
        expect(!b.SlowMotion.Active && b.Player.Life == 855, "ordinary block leaves speed unchanged");
        b = Clash();
        b.Step(Dt, Idle with { E = true });
        AfterStop(b);
        Advance(b, 13);
        expect(!b.SlowMotion.Active && b.Player.ReturnHit && b.Player.Connected, "E buffered through hit stop");
        b = Clash();
        AfterStop(b);
        Advance(b, 4);
        b.Step(Dt, Idle with { Swing = true });
        b.Step(Dt, Idle with { Swing = true, E = true });
        expect(b.Player.ReturnHit && b.Player.Action == Move.Punch && b.SlowMotion.Active, "counter interrupts held attack");
        b.Begin(1);
        expect(!b.SlowMotion.Active && b.Player.Counter == 0 && b.Stop == 0, "next room clears slow motion");
    }
}

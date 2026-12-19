using Godot;
using System;

// 万鬼归寂's contact beat is presentation-only. These checks pin both its
// curve and the separation between the hero/shockwave clock and the launch
// clock, so a future feel tweak cannot silently turn it into a gameplay slow.
static class UltimateBeatChecks
{
    const float Dt = 1f / 60;
    static readonly Command Idle = new(Vector2.Zero, new(4, 0));

    public static void Run(Action<bool, string> expect)
    {
        var beat = new UltimateBeat();
        expect(!beat.Active && beat.Rate == 1 && beat.Strength == 0, "ultimate beat rests at normal speed before contact");
        beat.Start();
        bool held = beat.Active && Mathf.IsEqualApprox(beat.Rate, UltimateBeat.SlowRate) &&
            Mathf.IsEqualApprox(beat.Strength, 1);
        for (int i = 0; i < 9; i++) beat.Advance(Dt);
        held &= Mathf.IsEqualApprox(beat.Rate, UltimateBeat.SlowRate);
        beat.Advance(Dt);
        held &= beat.Rate > UltimateBeat.SlowRate && beat.Rate < 1;
        for (int i = 0; i < 8; i++) beat.Advance(Dt);
        expect(held && !beat.Active && beat.Rate == 1 && beat.Strength == 0,
            "ultimate beat holds at 34% for 0.16s, eases back in 0.10s and always restores 100%");

        var b = new Battle(214);
        b.Begin(Rooms.Finale);
        b.Doors.Clear(); b.Wave = b.Waves;
        b.Player.Pos = Vector2.Zero; b.Player.Energy = 4;
        var inner = new Mob(Role.Elite, new(2.0f, 0), 1) { SpawnTime = 0, Stagger = 30 };
        var outer = new Mob(Role.Elite, new(4.0f, 0), 2) { SpawnTime = 0, Stagger = 30 };
        b.Foes.Add(inner); b.Foes.Add(outer);
        int kicks = 0, sounds = 0;
        b.Impulse = _ => kicks++;
        b.Audio = _ => sounds++;
        b.Step(Dt, Idle with { R = true });
        bool cast = b.Player.Action == Move.Ultimate && inner.Life == inner.Health &&
            b.UltimateImpact.Rate == 1 && b.ImpactClock == b.WorldClock;
        int guard = 0;
        while (!b.UltimateImpact.Active && guard++ < 60) b.Step(Dt, Idle);
        bool hit = cast && inner.Health - inner.Life == 312 && inner.ImpactStamp >= 0 && outer.ImpactStamp < 0 &&
            b.UltimateImpact.Active && Mathf.IsEqualApprox(b.UltimateImpact.Rate, UltimateBeat.SlowRate) &&
            b.Stop > 0 && kicks == 2;
        expect(hit, "R contact starts one 34% launch beat on the first body, stamps only targets already hit and adds the contact camera kick");

        while (b.Stop > 0) b.Step(Dt, Idle);
        double world0 = b.WorldClock, impact0 = b.ImpactClock;
        float heroAge0 = b.Player.Age;
        b.Step(Dt, Idle);
        bool scoped = b.UltimateImpact.Active &&
            Mathf.IsEqualApprox((float)(b.WorldClock - world0), Dt) &&
            Mathf.IsEqualApprox((float)(b.ImpactClock - impact0), Dt * UltimateBeat.SlowRate) &&
            Mathf.IsEqualApprox(b.Player.Age - heroAge0, Dt) && b.Player.Action == Move.Ultimate;
        expect(scoped, "during the beat the hero and shockwave keep full speed; only launched-body presentation time runs at 34%");

        double hitInnerAt = b.WorldClock;
        double hitOuterAt = -1;
        int beatSteps = 1;
        for (int i = 0; i < 80 && (outer.Life == outer.Health || b.UltimateImpact.Active); i++)
        {
            bool active = b.UltimateImpact.Active;
            b.Step(Dt, Idle);
            if (active) beatSteps++;
            if (outer.Life < outer.Health && hitOuterAt < 0) hitOuterAt = b.WorldClock;
        }
        double spread = hitOuterAt - hitInnerAt;
        expect(hitOuterAt > 0 && spread > .09 && spread < .17 && outer.Health - outer.Life == 312 &&
            b.UltimateImpact.Active == false && Mathf.IsEqualApprox(b.UltimateImpact.Rate, 1) &&
            b.ImpactClock < b.WorldClock && beatSteps is >= 15 and <= 18,
            "the outward wave reaches a farther body on its original real-time schedule and the launch clock settles back to normal");

        // A last-enemy R kill must hand the body's remaining flight to the
        // existing longer room-clear slow, never freeze it on a dead beat or
        // let it fly at full speed while the rest of the room is at 32%.
        var last = new Battle(279);
        last.BeginRoom(ExpeditionCatalog.Opening());
        last.Doors.Clear(); last.Wave = last.Waves; last.Foes.Clear();
        last.Player.Pos = Vector2.Zero; last.Player.Energy = 4;
        var only = new Mob(Role.Blade, new(1.7f, 0), 1) { SpawnTime = 0, Stagger = 0, Mark = 4 };
        last.Foes.Add(only);
        last.Step(Dt, Idle with { R = true });
        bool handedOff = false;
        for (int i = 0; i < 100 && !last.RoomClear.Triggered; i++)
            last.Step(Dt, Idle);
        if (last.RoomClear.Triggered)
        {
            while (last.Stop > 0) last.Step(Dt, Idle);
            double w0 = last.WorldClock, body0 = last.ImpactClock;
            last.Step(Dt, Idle);
            handedOff = !last.UltimateImpact.Active && last.UltimateImpact.Rate == 1 &&
                last.RoomClear.Active && Mathf.IsEqualApprox((float)(last.WorldClock - w0), Dt * RoomClearBeat.SlowRate) &&
                Mathf.IsEqualApprox((float)(last.ImpactClock - body0), Dt * RoomClearBeat.SlowRate) &&
                only.ImpactStamp >= 0;
        }
        expect(handedOff, "an R final kill hands launched bodies to the room-clear clock at 32% with no stacked slowdown");
    }
}

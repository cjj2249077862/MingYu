using Godot;
using System;
using System.Linq;

static partial class NightChecks
{
    static Battle SetStage(bool cut = false)
    {
        var b = new Battle(279);
        b.Begin(Rooms.Fork, hard: true);
        b.SpawnIn = 0;
        b.Step(Dt, new());
        foreach (var e in b.Foes)
        {
            e.SpawnTime = 0;
            e.Clock = 4;
            if (e.Kind == Role.Blade) e.Stagger = 20;
        }
        b.Play.Recovery = 0;
        b.Play.NextCut = cut;
        if (cut)
        {
            b.Foes[1].Pos = new(-1.83f, 1);
            b.Foes[2].Pos = new(1.83f, 1);
            b.Foes[1].Stagger = b.Foes[2].Stagger = 4;
            b.Player.Pos = new(0, 1);
        }
        b.Step(Dt, new());
        return b;
    }

    static void Theater(Action<bool, string> expect)
    {
        var b = SetStage();
        var p = b.Play;
        var a = p.Master.Pos;
        var partner = p.Partner;
        var mark = partner.Pos;
        expect(p.Cue == StageCue.Exchange && p.Actors.Count(e => e?.Bound == true) == 2 && partner.Kind == Role.Pike,
            "puppeteer attaches two strings and telegraphs a swap");
        Wait(b, 45);
        expect(p.Master.Pos == a && partner.Pos == mark && p.Cue == StageCue.Exchange,
            "both endpoints hold during the gold exchange tell");
        for (int i = 0; i < 40 && p.Cue != StageCue.Idle; i++) b.Step(Dt, new());
        expect(p.Master.Pos.DistanceTo(mark) < .09f && partner.Pos.DistanceTo(a) < .09f &&
            b.Player.Life == 900 && p.Swaps == 1 && partner.Clock > .45f && p.Master.Clock > .45f,
            "exchange swaps without dealing damage or striking during recovery");

        b = SetStage();
        p = b.Play;
        p.Partner.Life = 0;
        b.Step(Dt, new());
        expect(p.Cue == StageCue.Idle && p.Swaps == 0 && p.Partner == null && p.Actors.Count(e => e != null) == 1,
            "defeating the marked puppet cancels the swap without rebinding another target");

        b = SetStage(true);
        p = b.Play;
        var original = p.Marks[0];
        p.Actors[0].Pos = new(-7.6f, 3);
        Wait(b, 51);
        expect(p.Cue == StageCue.Sever && p.Threatened.All(v => v) && p.Marks[0] == original &&
            b.Player.Life == 900, "both sever circles stay locked to the telegraphed ground");
        for (int i = 0; i < 36; i++) b.Step(Dt, new(Vector2.Zero, p.Master.Pos, Guard: true));
        expect(b.Player.Life == 788 && b.Player.Counter == 0 && p.Cuts == 1 && p.Threatened.All(v => !v)
            && b.Cause == "傀儡戏师", "overlapping red circles hit once for 112 and cannot be guarded");

        b = SetStage(true);
        p = b.Play;
        Wait(b, 69);
        b.Step(Dt, new(Vector2.Down, Vector2.Down * 6, Dodge: true));
        Wait(b, 14);
        expect(b.Player.Life == 900 && p.Cuts == 1 && !b.SlowMotion.Active,
            "dashing through the sever impact avoids damage");
        b = SetStage(true);
        p = b.Play;
        b.Player.Pos = p.Marks[0];
        p.Actors[0].Life = 0;
        b.Step(Dt, new());
        bool oneLeft = !p.Threatened[0] && p.Threatened[1];
        Wait(b, 80);
        expect(oneLeft && p.Cuts == 1 && b.Player.Life == 900,
            "a dead puppet drops its own red circle, leaving the second active");
        b = SetStage(true);
        p = b.Play;
        p.Master.Life = 0;
        Wait(b, 94);
        expect(!b.Cleared && p.Cuts == 0 && p.Cue == StageCue.Idle && b.Player.Life == 900 &&
            !b.Foes.Any(e => e.Bound) && b.Wave == b.Waves && b.Doors.Count == 0,
            "defeating the puppeteer cancels the spell and the second cast of actors");
        b.Foes.Clear();
        Wait(b, 76);
        expect(b.Cleared, "no leftover curtain call can block the exit");

        b = SetStage();
        b.Foes.RemoveAll(e => e.Kind == Role.Blade);
        b.Step(Dt, new());
        bool pending = b.Doors.Count == 5 && b.Foes.Count == 3;
        b.Play.Master.Life = 0;
        b.Step(Dt, new());
        expect(pending && b.Doors.Count == 0 && b.Wave == 2, "killing the master after warning cancels pending reinforcements");
    }

}

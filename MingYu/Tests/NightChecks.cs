using Godot;
using System;
using System.Linq;

static partial class NightChecks
{
    const float Dt = 1f / 60;
    static void Wait(Battle battle, int ticks)
    {
        for (int i = 0; i < ticks; i++) battle.Step(Dt, new());
    }

    public static void Run(Action<bool, string> expect)
    {
        expect(Enumerable.Range(1, Rooms.Finale).Where(Rooms.HasChoice).SequenceEqual(new[] { 2, 4, 5 })
            && Rooms.GivesRank(4) && !Rooms.GivesRank(5) && Rooms.GivesGift(5) && !Rooms.GivesGift(6),
            "seven stations, three forks, four rank increases, five gifts");
        Market(expect);
        Theater(expect);
        Stairs(expect);
        var b = new Battle(10);
        b.Begin(Rooms.Fork, false, true);
        Wait(b, 190);
        b.Begin(Rooms.Fork, true, true);
        Wait(b, 130);
        bool theater = b.Play?.Master != null && b.Lamps == null && b.Assault == null;
        b.Begin(Rooms.Stairs);
        Wait(b, 124);
        bool steps = b.Assault is { Sent: > 0, Beats: 0 } && b.Play == null && !b.Foes.Any(f => f.Bound);
        b.Begin(Rooms.Finale);
        expect(theater && steps && b.Assault == null && b.Play == null && b.Lamps == null && b.Foes.Count == 0 &&
            b.Doors.Count == 1 && b.Doors[0].role == Role.King && b.Camera.Center == new Vector2(0, -.48f) &&
            b.Training == false && b.WorldClock == 0, "night rooms leave no lamps, strings, drum state, doors or camera drift at temple");
    }

    static void Market(Action<bool, string> expect)
    {
        var b = new Battle(279);
        b.Begin(Rooms.Fork, training: true);
        var towers = b.Foes.ToArray();
        var tower = towers[1];
        b.Player.Pos = tower.Pos + new Vector2(0, -2.45f);
        b.Player.Energy = 4;
        b.Step(Dt, new(Vector2.Zero, tower.Pos, R: true));
        Wait(b, 30);
        expect(towers.Length == 3 && towers.All(t => t.Lamp && !t.Light)
            && tower.Health - tower.Life == 312 && tower.Pos == LanternRite.Shrines[1] && tower.Kick == Vector2.Zero,
            "ultimate hits a stationary lantern without dragging it");
        bool anchored = true, capped = true, warned = true;
        for (int j = 0; j < 1320; j++)
        {
            b.Step(Dt, new());
            anchored &= b.Foes.Where(e => e.Lamp).Select(e => e.Pos).SequenceEqual(LanternRite.Shrines);
            capped &= b.Foes.Count(e => !e.Lamp) + b.Doors.Count <= LanternRite.Limit;
            warned &= b.Doors.All(d => d.point.DistanceTo(b.Player.Pos) >= 2.7f);
        }
        expect(anchored && capped && warned && b.Foes.Count == LanternRite.Limit + 3 && b.Lamps.Calls >= 2 && !b.Cleared,
            "a held market stabilizes at 12 minions, with three anchored towers");

        b.Begin(Rooms.Fork, training: true);
        b.SpawnIn = 0;
        b.Step(Dt, new());
        b.Foes.RemoveAll(e => !e.Lamp);
        b.Lamps.Delay = 0;
        b.Step(Dt, new());
        var sources = b.Lamps.Sources.ToArray();
        var spots = b.Doors.ToArray();
        int breaks = 0, before = b.Kills;
        b.Effects = n => { if (n.Kind == Effect.LampBreak) breaks++; };
        var near = new Mob(Role.Blade, sources[1].Pos + Vector2.Right * 1.85f, 81);
        var far = new Mob(Role.Blade, sources[1].Pos + Vector2.Right * 7.52f, 82);
        b.Foes.Add(near); b.Foes.Add(far);
        sources[1].Life = 0;
        b.Step(Dt, new());
        expect(breaks == 1 && b.Lamps.Broken == 1 && near.Life == 0 && near.Launch > 0 && far.Life == far.Health &&
            sources[0].Life == sources[0].Health && b.Kills == before + 1,
            "one broken tower launches nearby minions once, spares other towers and never counts as a kill");
        expect(b.Doors.SequenceEqual(new[] { spots[0], spots[2] }) &&
            b.Lamps.Sources.SequenceEqual(new[] { sources[0], sources[2] }),
            "breaking the middle tower cancels only its reserved spawn point");
        sources[0].Life = sources[2].Life = 0;
        Wait(b, 100);
        expect(breaks == 3 && b.Lamps.Broken == 3 && b.Doors.Count == 0 && b.Lamps.Sources.Count == 0 &&
            b.Foes.Count == 1 && !b.Cleared, "all towers down cancels pending summons and leaves the last fighter to defeat");
        far.Life = 0;
        Wait(b, 90);
        expect(b.Cleared && b.Wave == b.Waves && b.Foes.Count == 0 && breaks == 3, "market drains once after the final remnant");
    }
}

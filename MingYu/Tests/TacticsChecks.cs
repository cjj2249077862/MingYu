using Godot;
using System;
using System.Linq;

static partial class FieldChecks
{
    static void Formations(Action<bool, string> expect)
    {
        var bridge = new Battle(274);
        bridge.Begin(Rooms.Siege, training: true);
        var compact = new Battle(274);
        compact.Begin(Rooms.Siege, training: true);
        compact.ArrangeCrowd(CrowdDrill.Compact);
        expect(bridge.Field.Expanded && compact.Field.Fixed && compact.Field == Battlefield.Small &&
            bridge.Doors.Count == 6 && compact.Doors.Count == 6 &&
            bridge.Doors.Select(d => d.role).SequenceEqual(compact.Doors.Select(d => d.role)),
            "T starts on the expanded bridgehead while T -> 4 keeps the original compact formation");
        int[] sizes = [6, 8, 10, 12];
        bool counts = true, spread = true, safePosts = true;
        for (int wave = 0; wave < sizes.Length; wave++)
        {
            var spots = bridge.Doors.Select(d => d.point).ToArray();
            counts &= spots.Length == sizes[wave];
            safePosts &= spots.All(p => bridge.FreePosition(p, .5f));
            int regions = spots.Select(p =>
            {
                int best = 0; float d = float.PositiveInfinity;
                for (int k = 0; k < bridge.Field.Plan.Posts.Length; k++)
                {
                    float dd = p.DistanceSquaredTo(bridge.Field.Plan.Posts[k]);
                    if (dd < d) { d = dd; best = k; }
                }
                return best;
            }).Distinct().Count();
            spread &= regions >= Math.Min(3, bridge.Field.Plan.Posts.Length);
            bridge.SpawnIn = 0;
            bridge.Step(Dt, new());
            counts &= bridge.Foes.Count == sizes[wave];
            bridge.Foes.Clear();
            bridge.Step(Dt, new());
        }
        expect(counts && spread && safePosts,
            "expanded T waves keep 6/8/10/12 foes and distribute them across several entry, corner and end posts");
        var a = new Battle(32);
        a.Begin(2);
        var c = new Battle(32);
        c.Begin(2, true);
        expect(a.Field.Plan.Rects.Length >= 4 && c.Field.Plan.Rects.Length >= 4 &&
            a.Field.Plan.Area > 1800 && c.Field.Plan.Area > 1800 && a.Field.Plan.Posts.Length >= 4,
            "lantern lane and sealed court each use their own large multi-rect footprint and spawn posts");
        a.Begin(4); c.Begin(4, true);
        expect(a.Field.Plan.Width >= 50 && c.Field.Plan.Depth >= 44 &&
            a.Field.Plan.Posts.All(p => a.FreePosition(p, .5f)),
            "causeway and against-flow each have an expanded connected floor with safe marked posts");

        bool safe = true, inBounds = true;
        foreach (var (stage, hard) in Routes.Where(r => r.stage < 5))
        {
            var b = new Battle(87);
            b.Begin(stage, hard);
            while (b.Doors.Count != 0)
            {
                b.Player.Pos = b.Doors[0].point;
                b.Step(Dt, new());
                safe &= b.Doors.All(d => d.point.DistanceTo(b.Player.Pos) >= 3);
                var points = b.Doors.Select(d => d.point).ToArray();
                inBounds &= points.All(p => Close(b.Bounds(p), p));
                b.SpawnIn = 0;
                b.Step(Dt, new());
                safe &= b.Foes.All(e => points.Any(p => Close(e.Pos, p)));
                b.Foes.Clear();
                b.Step(Dt, new());
            }
        }
        expect(safe && inBounds, "entering a marked gate leaves 3m clearance and spawns exactly at the updated preview");
    }

    static Mob Add(Battle b, Role role, float x, float z = 0)
    {
        var e = new Mob(role, new(x, z), b.Foes.Count + 1) { SpawnTime = 0, Clock = 0 };
        b.Foes.Add(e);
        return e;
    }
    static void Footwork(Action<bool, string> expect)
    {
        var b = Empty();
        b.Foes.Clear();
        var left = Add(b, Role.Blade, 5, -1);
        var right = Add(b, Role.Blade, 5, 1);
        Add(b, Role.Blade, 5);
        for (int i = 0; i < 15; i++) b.Step(Dt, new());
        if (!(left.Pos.Y < -1.1f && right.Pos.Y > 1.1f && left.Pos.X < 5 && right.Pos.X < 5))
            GD.PrintErr($"MAP footwork debug left={left.Pos} right={right.Pos} state={left.Intent}/{right.Intent} moving={left.Moving}/{right.Moving}");
        expect(left.Pos.Y < -1.1f && right.Pos.Y > 1.1f && left.Pos.X < 5 && right.Pos.X < 5,
            "crowded blades peel to both sides while closing");
        b = Empty();
        b.Foes.Clear();
        Add(b, Role.Blade, 1.2f); Add(b, Role.Blade, -1.2f); Add(b, Role.Blade, 0, 1.22f);
        b.Step(Dt, new());
        bool stagger = b.Foes.Count(e => e.Intent == Intent.Wind) == 1;
        for (int i = 0; i < 38; i++) b.Step(Dt, new());
        expect(stagger && b.Foes.Count(e => e.Intent == Intent.Wind) > 1, "nearby blades stagger their commitment");
        foreach (var role in new[] { Role.Caster, Role.Pike })
        {
            b = Empty();
            var foe = Add(b, role, 1.42f);
            for (int i = 0; i < 12; i++) b.Step(Dt, new());
            bool retreated = foe.Pos.X > 1.84f;
            for (int i = 0; i < 42 && foe.Intent != Intent.Wind; i++) b.Step(Dt, new());
            expect(retreated && foe.Intent == Intent.Wind && foe.Pos.Length() < 3.7f,
                $"{role} retreats once then commits in reach");
        }
        b = Empty();
        var mage = Add(b, Role.Caster, 0, -8.8f);
        b.Step(Dt, new());
        bool walked = mage.Moving && mage.Intent == Intent.Track;
        for (int i = 0; i < 130 && mage.Intent != Intent.Wind; i++) b.Step(Dt, new());
        var locked = mage.Place;
        b.Step(Dt, new(Vector2.Right, Vector2.Up, Dodge: true));
        expect(walked && b.Camera.InCombatView(mage.Pos) && mage.Intent == Intent.Wind && mage.Place == locked &&
            !mage.Guardable && b.Player.Pos != locked, "an offscreen caster approaches before telegraphing a fixed dodge-only seal");
        b = Empty();
        var elite = Add(b, Role.Elite, 5.8f);
        for (int i = 0; i < 19; i++) b.Step(Dt, new());
        bool angle = Math.Abs(elite.Pos.Y) > .1f;
        for (int i = 0; i < 190 && elite.Attack != Strike.Follow; i++) b.Step(Dt, new());
        if (!angle || elite.Attack != Strike.Follow || elite.Duration != .49f)
            GD.PrintErr($"MAP elite debug angle={angle} pos={elite.Pos} attack={elite.Attack} duration={elite.Duration} intent={elite.Intent}");
        expect(angle && elite.Attack == Strike.Follow && elite.Duration == .49f,
            "elite pressures diagonally before the original two-hit sequence");
    }

    static void EdgeCounter(Action<bool, string> expect)
    {
        foreach (var role in new[] { Role.King, Role.Elite, Role.Weaver })
        {
            var b = Empty(role == Role.King ? Rooms.Finale : Rooms.Siege);
            b.Player.Pos = b.Bounds(new(100, -60));
            for (int i = 0; i < 70; i++) b.Step(Dt, new());
            var e = Add(b, role, b.Player.Pos.X - 2.2f, b.Player.Pos.Y);
            int cues = 0;
            for (int j = 0; j < 130 && e.Intent != Intent.Impact; j++)
            {
                bool cue = b.ParryCue(e);
                if (cue) cues++;
                var scale = 1600 / FollowCamera.Width;
                var mouse = FollowCamera.Project(e.Pos, 0, b.Camera.Center, scale);
                b.Step(Dt, new(Vector2.Zero, FollowCamera.Ground(mouse, b.Camera.Center, scale),
                    GuardPressed: cue && cues == 13));
            }
            bool caught = b.Camera.Center.X > 2 && cues == 15 && b.SlowMotion.Rate == .2f && b.Player.Life == 900;
            for (int j = 0; j < 12; j++) b.Step(Dt, new(Vector2.Zero, e.Pos));
            b.Step(Dt, new(Vector2.Zero, e.Pos, E: true));
            for (int j = 0; j < 15; j++) b.Step(Dt, new(Vector2.Zero, e.Pos));
            expect(caught && !b.SlowMotion.Active && b.Player.ReturnHit && e.Life == e.Health - 120,
                $"{role} corner parry, 15 visible ticks, +50 ms tap, 20% speed, original 120 counter");
        }
    }
}

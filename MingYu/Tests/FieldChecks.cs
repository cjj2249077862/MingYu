using System;
using System.Linq;
using Godot;
using static System.MathF;

static partial class FieldChecks
{
    const float Dt = 1f / 60;
    static readonly Vector2 Home = new(0, -.48f);
    static bool Close(Vector2 a, Vector2 b) => a.DistanceSquaredTo(b) < .000001f;
    static readonly (int stage, bool hard)[] Routes = [(1, false), (2, false), (2, true),
        (3, false), (4, false), (4, true), (Rooms.Fork, false), (Rooms.Fork, true),
        (Rooms.Stairs, false), (Rooms.Finale, false)];

    static Battle Empty(int stage = Rooms.Siege, bool hard = false)
    {
        Battle b = new(443);
        b.Begin(stage, hard, stage != Rooms.Finale);
        b.Doors.Clear();
        b.Wave = b.Waves;
        b.Player.Pos = Vector2.Zero;
        // Keep the room live while driving actual inputs into the edges.
        b.Foes.Add(new(Role.Blade, new(6, -5), 54) { Stagger = 120, SpawnTime = 0 });
        return b;
    }

    static void Edges(Action<bool, string> expect)
    {
        bool inside = true, moving = true, solids = true;
        foreach (var (stage, hard) in Routes)
        {
            var f = Battlefield.For(stage, hard);
            var plan = f.Plan;
            bool stageInside = plan != null && f.Expanded && Close(f.Limit(plan.Center), plan.Center);
            foreach (var r in plan.Rects) stageInside &= plan.Contains(r.Center);
            foreach (var e in plan.Edges)
                stageInside &= plan.Contains(e.Center) && Abs(e.Outward.Length() - 1f) < .0001f;
            foreach (var w in plan.Walls)
                solids &= !plan.Free(w.Center, .2f) && !f.Free(w.Center, .2f);
            foreach (var p in plan.Pillars) solids &= !plan.Free(p.Pos, .2f);
            var b = new Battle(91);
            b.Begin(stage, hard);
            var dirs = new[] { Vector2.Right, Vector2.Down, Vector2.Left, Vector2.Up,
                new Vector2(1, -1).Normalized(), new Vector2(-1, 1).Normalized() };
            for (int i = 0; i < 420 && b.Player.Life > 0 && !b.Cleared; i++)
            {
                var dir = dirs[(i / 70) % dirs.Length];
                b.Step(Dt, new Command(dir, b.Player.Pos + dir * 6f, Dodge: i % 61 == 0, Guard: i % 43 == 0));
                moving &= b.FreePosition(b.Player.Pos, Battle.BodyRadius) && plan.Contains(b.Player.Pos);
            }
            moving &= b.Player.Pos.X >= plan.MinX - .001f && b.Player.Pos.X <= plan.MaxX + .001f &&
                b.Player.Pos.Y >= plan.MinY - .001f && b.Player.Pos.Y <= plan.MaxY + .001f;
            if (!stageInside || !moving) GD.PrintErr($"MAP edge debug {stage}/{hard}: inside={stageInside} moving={moving} player={b.Player.Pos} life={b.Player.Life} cleared={b.Cleared}");
            inside &= stageInside;
        }
        expect(inside && moving, "all ten multi-rectangle outlines keep running, dashing and guarding on free ground");
        expect(solids, "walls and pillars are excluded from free space and cannot be aimed onto");
        bool clamped = true;
        foreach (var (stage, hard) in Routes)
        {
            var f = Battlefield.For(stage, hard);
            var far = f.Limit(new Vector2(500, -500));
            clamped &= f.Plan.Contains(far) && f.Plan.Free(far, 0);
            foreach (var w in f.Plan.Walls) clamped &= f.Plan.Free(f.Limit(w.Center), 0);
        }
        expect(clamped, "defensive position clamping returns a walkable point outside walls and pillars");
    }

    static void Follow(Action<bool, string> expect)
    {
        var f = Battlefield.For(Rooms.Siege, false);
        var rig = new FollowCamera();
        rig.Track(f, new(1, -.8f), Dt);
        expect(rig.Center.DistanceTo(Home) < .001f && rig.Shot == rig.Center,
            "short melee steps leave the expanded hall's camera at rest");
        var remote = new Vector2(13, 10);
        rig.Track(f, remote, Dt);
        bool smooth = rig.Center.X > 0 && rig.Center.X < 2;
        for (int i = 0; i < 120; i++)
        {
            var prev = rig.Center;
            rig.Track(f, remote, Dt);
            smooth &= prev.X <= rig.Center.X + .00001f && prev.Y <= rig.Center.Y + .00001f;
        }
        var end = rig.Center;
        var expected = f.Plan.Center + new Vector2(10.75f, 7.37f);
        bool reached = end.DistanceTo(expected) < .03f;
        for (int i = 0; i < 180; i++) rig.Track(f, new Vector2(900, 700), Dt);
        var rails = f.Plan.Center + new Vector2(f.Plan.Width * .5f - 8.75f, f.Plan.Depth * .5f - 5.05f + Home.Y);
        expect(smooth && reached && rig.Center.DistanceTo(rails) < .03f,
            "expanded camera eases smoothly to the follow target and stops at its rails");
        var beforePause = rig.Center;
        rig.Track(f, -remote, 0);
        expect(rig.Center == beforePause, "paused follow does not move");
        var fixedCam = new FollowCamera();
        fixedCam.Track(Battlefield.Small, remote, 4);
        expect(fixedCam.Center == Home, "original field keeps the fixed camera");
        expect(FollowCamera.Width > 27.8f && FollowCamera.Pitch > 50f * PI / 180f &&
            FollowCamera.TemplePitch > PI / 4, "campaign camera pulls back slightly and lifts above the old pitch");
        bool invert = true, zoom = true;
        foreach (var point in new[] { -remote, Vector2.Zero, new Vector2(8, 4), remote })
            foreach (var z in new[] { 0, .012f, .05f, .075f })
            {
                var center = end.Lerp(remote, z) + new Vector2(.17f, -.09f);
                float scale = 1600 / (FollowCamera.Width * (1 - z));
                var p = FollowCamera.Project(point, 0, center, scale);
                invert &= Close(point, FollowCamera.Ground(p, center, scale));
                zoom &= Close(FollowCamera.Project(remote, 0, end, 1600 / FollowCamera.Width),
                    FollowCamera.Project(remote, 0, end.Lerp(remote, z), scale));
            }
        expect(invert && zoom, "aim unprojects after pan, shake and zoom, parry zoom stays on the hero");
        var b = Empty();
        for (int j = 0; j < 65; j++) b.Step(Dt, new(Vector2.Right, remote));
        var hold = b.Camera.Center;
        b.Stop = .06f;
        for (int j = 0; j < 4; j++) b.Step(Dt, new(Vector2.Left, remote));
        expect(hold.X > 2 && b.Camera.Center == hold, "hit stop freezes camera follow without discarding the base position");
        b.Begin(2, true);
        expect(b.Camera.Center == Home && b.Field.Site == Site.SealedCourt, "changing floors drops previous pan");
    }

    static void Framing(Action<bool,string> expect)
    {
        float scale = 1600 / FollowCamera.Width;
        var camera = new FollowCamera();
        bool safe = true, smooth = true, aligned = true;
        foreach (var route in Routes)
        {
            var field = Battlefield.For(route.stage, route.hard);
            var plan = field.Plan;
            camera.Reset(field);
            float pitch = route.stage == Rooms.Finale ? FollowCamera.TemplePitch : FollowCamera.Pitch;
            var stops = plan.Posts.Prepend(new Vector2(0, 1.1f)).ToArray();
            for (int k = 0; k < stops.Length; k++)
            {
                var from = k == 0 ? stops[0] : stops[k - 1];
                for (int step = 1; step <= 42; step++)
                {
                    var pos = from.Lerp(stops[k], step / 42f);
                    var before = camera.Center;
                    camera.Track(field, pos, Dt);
                    smooth &= camera.Shot == camera.Center;
                    var pixel = FollowCamera.Project(pos, 0, camera.Shot, scale, pitch);
                    safe &= pixel.X is > 90 and < 1510 && pixel.Y is > 88 and < 828;
                    aligned &= pos.DistanceTo(FollowCamera.Ground(pixel, camera.Shot, scale, pitch)) < .001f;
                    if (pixel.X is <= 90 or >= 1510 || pixel.Y is <= 88 or >= 828)
                        GD.PrintErr($"MAP frame debug {route.stage}/{route.hard} pos={pos} center={camera.Center} pixel={pixel}");
                }
            }
        }
        expect(safe && smooth, "expanded routes keep the hero inside the visible safe area while the camera follows smoothly");
        expect(aligned, "ground projection and cursor unprojection stay inverse across every expanded route");
        var actual = new Battle(43);
        actual.Begin(1);
        actual.Camera.Track(actual.Field, actual.Player.Pos, .35f);
        var heroPixel = FollowCamera.Project(actual.Player.Pos, 0, actual.Camera.Shot, scale);
        expect(actual.Field.Expanded && actual.Camera.Center == actual.Camera.Shot &&
            heroPixel.X is > 500 and < 1100 && heroPixel.Y is > 480 and < 760,
            "opening hall frames the hero near the middle with room for the surrounding street");
        camera.Reset(Battlefield.Dojo);
        var fixedShot = camera.Shot;
        camera.Track(Battlefield.Dojo, new(0,6), 1);
        expect(Close(camera.Center,Home) && Close(fixedShot, TempleFrame.Drill) &&
            Close(fixedShot,camera.Shot), "temple drill holds its raised frame throughout the fight");
        bool compact = true;
        foreach (var drill in new[] { CrowdDrill.Melee, CrowdDrill.Gather, CrowdDrill.Toll, CrowdDrill.Compact })
        {
            var practice = new Battle(33);
            practice.Begin(Rooms.Siege,training:true);
            practice.ArrangeCrowd(drill);
            compact &= practice.Field.Fixed && Close(practice.Camera.Shot, Home);
            foreach (var point in practice.Field.Outline())
            {
                var p = FollowCamera.Project(point,0,practice.Camera.Shot,scale);
                compact &= p.X is > 120 and < 1480 && p.Y is > 137 and < 759;
            }
        }
        expect(compact,"switching all four T drills restores the fixed arena framing");
    }

    static void SkillClearance(Action<bool, string> expect)
    {
        // Project the complete left rail through both HUD layouts, including
        // the extra caption that appears when a counter becomes available.
        bool clear = true, stable = true;
        foreach (bool captions in new[] { false, true })
        {
            var previous = new Vector2(34, 119);
            int top = (int)MathF.Ceiling(Hud.FirstSkillY - 56), bottomRail = (int)MathF.Floor(Hud.LastSkillY + 56);
            for (int y = 119; y <= 790; y++)
            {
                var tip = Hud.ClearSkillBar(new Vector2(34, y), captions);
                if (y >= top && y <= bottomRail) clear &= tip.X >= (captions ? 151 : 107);
                if (y < 430) clear &= tip.X == 34;
                stable &= tip.Y == y && Abs(tip.X - previous.X) < 4;
                previous = tip;
            }
            var bottom = new Vector2(800, 790);
            clear &= Hud.ClearSkillBar(bottom, captions) == bottom;
        }
        expect(clear && stable, "offscreen arrows clear compact skills and training or counter labels");
    }

    public static void Run(Action<bool, string> expect)
    {
        var grounds = Routes.Select(p => Battlefield.For(p.stage, p.hard)).ToArray();
        expect(grounds.Select(f => f.Site).Distinct().Count() == 10 &&
            grounds.All(f => f.Width > Battlefield.Small.Width && f.Depth > Battlefield.Small.Depth),
            "seven stations and three forks have ten enlarged battlefields");
        Edges(expect);
        Follow(expect);
        Framing(expect);
        SkillClearance(expect);
        Formations(expect);
        Footwork(expect);
        EdgeCounter(expect);
    }
}

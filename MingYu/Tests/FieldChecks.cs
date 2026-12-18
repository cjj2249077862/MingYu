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
        bool inside = true, visible = true, angled = true;
        foreach (var (stage, hard) in Routes)
        {
            var f = Battlefield.For(stage, hard);
            var outline = f.Outline();
            foreach (var p in outline) inside &= Close(p, f.Limit(p));
            foreach (var dir in new[] { Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right,
                new Vector2(1, -1), new Vector2(-1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
            {
                var b = Empty(stage, hard);
                var rig = new FollowCamera();
                var edge = f.Limit(dir * 80);
                inside &= Close(f.Limit(edge), edge) && Abs(edge.X) <= f.X && Abs(edge.Y) <= f.Z;
                angled &= Abs(edge.X) + Abs(edge.Y) <= f.X + f.Z - f.Cut + .0001f;
                for (int i = 0; i < 240; i++)
                {
                    b.Step(Dt, new(dir, dir * 50, Dodge: i % 74 == 0));
                    inside &= Close(b.Field.Limit(b.Player.Pos), b.Player.Pos);
                    rig.Track(f, f.Limit(dir * (i * .13f)), Dt);
                }
                var pixel = FollowCamera.Project(edge, 0, rig.Center, 1600 / FollowCamera.Width);
                visible &= pixel.X is > 210 and < 1390 && pixel.Y is > 191 and < 702;
            }
        }
        expect(inside && angled, "all ten field outlines, running, dashes and clipped corners share one boundary");
        expect(visible, "settled camera leaves HUD-safe space for the player in every corner");
        var bridge = Empty();
        for (int i = 0; i < 120; i++)
            bridge.Step(Dt, new(Vector2.Up, Vector2.Up * 16, Dodge: i == 0 || i == 21));
        expect(bridge.Player.Pos.Y < -11.95f && bridge.Camera.Center.Y < -6.7f, "two dashes and running cross the old north wall");
        bridge.Step(Dt, new(Vector2.Zero, new(0, -80), Q: true));
        expect(Close(bridge.Player.Target, new(0, -12)), "Q aim clamps to the visible bridge rim");
        bridge.Foes[0].Pos = new(17, 10);
        bridge.Foes[0].Kick = new(70, 80);
        bridge.Step(Dt, new());
        expect(Close(bridge.Foes[0].Pos, bridge.Bounds(bridge.Foes[0].Pos)), "knockback cannot escape a sloping corner");
    }

    static void Follow(Action<bool, string> expect)
    {
        var f = Battlefield.For(Rooms.Siege, false);
        var rig = new FollowCamera();
        rig.Track(f, new(1, -.8f), 1);
        expect(rig.Center == Home, "short melee steps leave the camera at rest");
        var remote = new Vector2(13, 10);
        rig.Track(f, remote, Dt);
        bool smooth = rig.Center.X > 0 && rig.Center.X < 2;
        for (int i = 0; i < 120; i++)
        {
            var prev = rig.Center;
            rig.Track(f, remote, Dt);
            smooth &= prev.X <= rig.Center.X && prev.Y <= rig.Center.Y;
        }
        var end = rig.Center;
        rig.Track(f, new(18, 12), 1);
        expect(smooth && Close(rig.Center, end), "camera follows smoothly then stops at its rails");
        var beforePause = rig.Center;
        rig.Track(f, -remote, 0);
        expect(rig.Center == beforePause, "paused follow does not move");
        var fixedCam = new FollowCamera();
        fixedCam.Track(Battlefield.Small, remote, 4);
        expect(fixedCam.Center == Home, "original field keeps the fixed camera");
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

    public static void Run(Action<bool, string> expect)
    {
        var grounds = Routes.Select(p => Battlefield.For(p.stage, p.hard)).ToArray();
        expect(grounds.Select(f => f.Site).Distinct().Count() == 10 &&
            grounds.All(f => f.Width > Battlefield.Small.Width && f.Depth > Battlefield.Small.Depth),
            "seven stations and three forks have ten enlarged battlefields");
        Edges(expect);
        Follow(expect);
        Formations(expect);
        Footwork(expect);
        EdgeCounter(expect);
    }
}

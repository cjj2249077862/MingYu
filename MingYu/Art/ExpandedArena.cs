using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Figure;

// Release 0.2's campaign halls. Floors and kerbs are batched once per visited
// layout; solid blockers and breakables are separate models so the former can
// occlude and the latter can disappear when struck.
internal sealed partial class Arena
{
    static readonly int[] Signs = [-1, 1];

    void BuildExpandedArena(Node3D parent, Battlefield field)
    {
        var plan = field.Plan;
        var c = Colors(field.Site);
        m.Finish = Shapes.Surface.Canal;
        m.Box(plan.Center.X, -.72f, plan.Center.Y, plan.Width + 22, .2f, plan.Depth + 22, c.Water);
        m.Finish = Shapes.Surface.Solid;
        foreach (var r in plan.Rects) FloorHall(r, field, c);
        ExpandInlays(field, plan, c);
        ScatterHallFloor(plan, field, c);
        DressKerb(plan, field, c);
        Shapes.Attach(parent, m.Bake(), shadow: false);
        m = new();
        DressHallEdges(plan, field);
        BuildSolidModels(parent, plan, field);
        // The paving was baked before edge dressing. Upload the second batch
        // as well, including the actual barriers used by expedition routes.
        Shapes.Attach(parent, m.Bake()).Name = "StreetScenery";
        BuildBreakables(parent, plan);
    }

    MapRect Hall(MapPlan p, string name) => p.Rects.First(r => r.Name == name);

    void FloorHall(MapRect r, Battlefield f, Palette c)
    {
        bool boards = f.Site is Site.Causeway or Site.Playhouse;
        if (!boards)
        {
            int tone = f.Site switch
            {
                Site.SpiritMarket => 0xa9ede6, Site.AgainstFlow => 0xcedaf8,
                Site.SealedCourt => 0xffcee7, Site.Stairway => 0xd8cbdc,
                Site.LanternRow => 0xffe6d2, Site.Sanctuary => 0xffe4c9, _ => 0xffffff
            };
            m.Finish = Shapes.Surface.Slate;
            m.Quad(W(new(r.X0 + .008f, r.Y0 + .008f)), W(new(r.X1 - .008f, r.Y0 + .008f)),
                W(new(r.X1 - .008f, r.Y1 - .008f)), W(new(r.X0 + .008f, r.Y1 - .008f)), tone);
            m.Finish = Shapes.Surface.Solid;
        }
        else
        {
            float step = .63f, length = 4.8f;
            int rows = (int)Ceiling(r.Depth / step);
            step = r.Depth / rows;
            for (int j = 0; j < rows; j++)
            {
                float z = r.Y0 + (j + .5f) * step;
                for (float x = r.X0 - (j % 2) * length * .5f; x < r.X1 - .025f; x += length)
                {
                    float from = Max(x, r.X0) + .012f, to = Min(x + length, r.X1) - .012f;
                    if (to - from <= .023f) continue;
                    float tint = F(.88f, 1.065f);
                    m.Finish = Shapes.Surface.Plank;
                    m.Quad(W(new(from, z - step * .5f + .009f)), W(new(to, z - step * .5f + .009f)),
                        W(new(to, z + step * .5f - .009f)), W(new(from, z + step * .5f - .009f)), c.Tile, tint);
                    m.Finish = Shapes.Surface.Solid;
                    float mid = (from + to) * .5f;
                    m.Box(from + .13f, .012f, z, .067f, .008f, .058f, c.Line);
                    m.Box(mid, .012f, z + .15f, (to - from) * F(.35f, .81f), .008f, .024f, c.Tile, 0, tint * .86f);
                }
            }
        }
        // Quiet wayfinding frame inset from each hall wall. Low contrast enough
        // that floor carving cannot be confused with an attack telegraph.
        float i0 = r.X0 + .72f, i1 = r.X1 - .72f, j0 = r.Y0 + .72f, j1 = r.Y1 - .72f;
        Beam(new(i0, j0), new(i1, j0), .008f, .17f, c.Line);
        Beam(new(i1, j0), new(i1, j1), .008f, .17f, c.Line);
        Beam(new(i1, j1), new(i0, j1), .008f, .17f, c.Line);
        Beam(new(i0, j1), new(i0, j0), .008f, .17f, c.Line);
        Beam(new(i0 + .31f, j0 + .31f), new(i1 - .31f, j0 + .31f), .009f, .045f, c.Accent);
        Beam(new(i1 - .31f, j0 + .31f), new(i1 - .31f, j1 - .31f), .009f, .045f, c.Accent);
        Beam(new(i1 - .31f, j1 - .31f), new(i0 + .31f, j1 - .31f), .009f, .045f, c.Accent);
        Beam(new(i0 + .31f, j1 - .31f), new(i0 + .31f, j0 + .31f), .009f, .045f, c.Accent);
        foreach (int sx in Signs) foreach (int sy in Signs)
        {
            var q = new Vector2(sx < 0 ? i0 : i1, sy < 0 ? j0 : j1);
            m.Box(q.X, .013f, q.Y, .62f, .01f, .62f, c.Line, Pi4);
            m.Box(q.X, .017f, q.Y, .30f, .006f, .30f, c.Accent, Pi4);
        }
    }

    void Emblem(Vector2 at, float radius, bool peony, int tint, int ring)
    {
        m.Medallion(new Vector3(at.X, .014f, at.Y), radius, peony, tint);
        m.Band(at.X, .018f, at.Y, radius * .985f, .068f, ring, 64);
        m.Band(at.X, .019f, at.Y, radius * 1.035f, .025f, ring, 64);
    }

    void ExpandInlays(Battlefield f, MapPlan p, Palette c)
    {
        switch (f.Site)
        {
            case Site.Crossroads:
                Emblem(Hall(p, "中心集市").Center, 4.55f, false, 0xe5cdb1, c.Accent);
                m.Box(0, .012f, 0, 9.7f, .008f, .26f, c.Accent);
                m.Box(0, .013f, 0, .26f, .008f, 9.7f, c.Accent);
                break;
            case Site.LanternRow:
                foreach (var r in p.Rects)
                {
                    float radius = Min(3.1f, Min(r.Width, r.Depth) * .24f);
                    Emblem(r.Center, radius, r.Name == "灯下前庭", r.Name is "东长街" or "灯下前庭" ? 0xf3d3b0 : 0xd4b6a0, r.Name == "灯下前庭" ? c.Accent : c.Line);
                }
                break;
            case Site.SealedCourt:
                Emblem(Hall(p, "中庭").Center, 4.43f, false, 0xf3c5cd, c.Accent);
                var centre = Hall(p, "中庭").Center;
                for (int i = 0; i < 8; i++)
                {
                    var u = Vector2.FromAngle(i * Pi4);
                    for (int k = 0; k < 3; k++)
                    {
                        var a = centre + u * (5.18f + k * 1.23f);
                        m.Box(a.X, .009f, a.Y, .49f, .006f, .125f, c.Line, u.Angle());
                        var e = centre + u * (5.28f + k * 1.23f);
                        Beam(e, e + u.Rotated(Pi4) * .27f, .012f, .09f, c.Accent);
                    }
                }
                foreach (var r in p.Rects.Where(r => r.Name.EndsWith("封院")))
                    Emblem(r.Center, 3.15f, true, 0xd4a6be, c.Accent);
                break;
            case Site.Bridgehead:
                Emblem(Vector2.Zero, 5.32f, false, 0xffe8bd, c.Accent);
                for (int i = 0; i < 4; i++)
                {
                    var d = Vector2.FromAngle((i * 2 + 1) * Pi4) * 7.45f;
                    Mooring(d, c);
                }
                break;
            case Site.Causeway:
                foreach (var r in p.Rects)
                    Emblem(r.Center, Min(2.65f, Min(r.Width, r.Depth) * .23f), r.Name == "北栈台", 0xf0cfa8, c.Accent);
                break;
            case Site.AgainstFlow:
                foreach (var r in p.Rects)
                    Emblem(r.Center, Min(2.5f, Min(r.Width, r.Depth) * .22f), r.Name == "中庭", 0xb7c8ef, 0x655b7a);
                for (int i = -2; i <= 2; i++)
                    Beam(new Vector2(-23, i * 3.7f), new Vector2(-1, i * 3.7f - 5.4f), .011f, .12f, 0x857365);
                break;
            case Site.SpiritMarket:
                foreach (var shrine in LanternRite.Shrines)
                {
                    m.Medallion(new Vector3(shrine.X, .012f, shrine.Y), 2.48f, false, 0x99ffda);
                    m.Band(shrine.X, .015f, shrine.Y, 2.37f, .06f, c.Accent, 56);
                }
                Emblem(Hall(p, "北祠").Center, 2.25f, false, 0xaeeee1, c.Accent);
                foreach (float x in new[] { -23f, -17f, 17f, 23f })
                    m.Band(x, .012f, -9.8f, .7f, .045f, c.Accent, 32);
                break;
            case Site.Playhouse:
                var stage = Hall(p, "戏台正厅").Center;
                Emblem(stage, 6.35f, true, 0xfad8de, 0xc78350);
                foreach (int side in Signs)
                {
                    m.Box(side * 8.65f, .011f, stage.Y, .45f, .006f, 14.7f, c.Line);
                    m.Box(side * 8.65f, .014f, stage.Y, .07f, .006f, 14.7f, c.Accent);
                }
                Emblem(Hall(p, "乐池").Center, 3.5f, false, 0xf1c7b4, 0xaa6c50);
                Emblem(Hall(p, "后台").Center, 3.25f, false, 0xc99aa8, 0x8b586f);
                break;
            case Site.Stairway:
                var low = Hall(p, "下阶广场"); var mid = Hall(p, "中阶平台"); var upper = Hall(p, "上阶山门");
                m.Box(0, .006f, (upper.Y0 + low.Y1) * .5f, 6.03f, .008f, low.Y1 - upper.Y0 - .26f, 0x381c28);
                for (int j = 0; j < 10; j++)
                {
                    float z = -23.6f + j * 5.55f;
                    m.Box(0, .016f, z, 5.53f, .008f, .16f, c.Accent);
                    if (j % 2 == 0)
                    {
                        m.Medallion(new Vector3(0, .021f, z), .97f, true, 0xf6cfa8);
                        foreach (int side in Signs)
                        {
                            m.Box(side * 2.2f, .019f, z, .29f, .006f, .29f, c.Accent, Pi4);
                            m.Box(side * 2.2f, .023f, z, .15f, .005f, .15f, 0x7a2826, Pi4);
                        }
                    }
                }
                foreach (var r in p.Rects.Where(r => r.Name is "西侧步道" or "东侧步道" or "西悬廊" or "东悬廊"))
                {
                    m.Box(r.Center.X, .009f, r.Center.Y, .11f, .006f, r.Depth - 1.9f, c.Accent);
                }
                break;
            case Site.Sanctuary:
                Lotus(Vector2.Zero, 5.6f, 16, c);
                for (int i = 0; i < 8; i++)
                {
                    var dir = Vector2.FromAngle(i * Pi4);
                    for (int k = 0; k < 3; k++)
                    {
                        float rr = 6.19f + k * .32f;
                        Beam(dir * rr - dir.Orthogonal() * .67f, dir * rr + dir.Orthogonal() * .67f,
                            .014f, .15f, (i >> k & 1) == 0 ? c.Line : c.Accent);
                    }
                }
                Emblem(Hall(p, "北供台").Center, 2.6f, false, 0xeacda8, c.Accent);
                foreach (int side in Signs)
                    m.Box(side * 7.6f, .012f, Hall(p, "北供台").Center.Y, .72f, .008f, 8.5f, c.Accent);
                break;
        }
    }

    void ScatterHallFloor(MapPlan p, Battlefield f, Palette c)
    {
        foreach (var r in p.Rects)
        {
            int count = (int)(r.Area * .5f);
            for (int i = 0; i < count; i++)
            {
                var q = new Vector2(F(r.X0 + .32f, r.X1 - .32f), F(r.Y0 + .32f, r.Y1 - .32f));
                if (q.DistanceTo(r.Center) < 3.4f && r.Name is "中庭" or "戏台正厅" or "中央佛坪" || p.BlockedBySolid(q, .32f)) continue;
                if (f.Site is Site.Crossroads or Site.LanternRow or Site.SealedCourt or Site.Bridgehead or Site.AgainstFlow)
                {
                    if (i % 3 != 0 && (Abs(q.X - r.Center.X) > r.Width * .31f || i % 2 == 0)) RedMaple(q, F(0, Tau), F(.066f, .19f));
                    continue;
                }
                float s = F(.03f, .105f), a = F(0, Tau);
                int tint = i % 3 == 0 ? 0xdf9c58 : f.Site is Site.Sanctuary or Site.Stairway ? 0xd7b77a : 0xb74c32;
                var u = Vector2.FromAngle(a) * s; var v = u.Orthogonal() * .5f;
                m.Tri(W(q - u, .027f), W(q + v, .028f), W(q + u, .03f), tint);
                m.Tri(W(q - u, .027f), W(q - v, .027f), W(q + u, .03f), tint, .74f);
            }
        }
    }

    void DressKerb(MapPlan plan, Battlefield f, Palette c)
    {
        foreach (var e in plan.Edges)
        {
            float length = e.Length;
            int pieces = Math.Max(1, (int)Ceiling(length / 1.36f));
            bool carved = f.Site is Site.Crossroads or Site.LanternRow;
            m.Finish = carved ? Shapes.Surface.Carving : Shapes.Surface.Solid;
            float yaw = e.AlongY ? PI * .5f : 0;
            for (int j = 0; j < pieces; j++)
            {
                var at = e.A.Lerp(e.B, (j + .5f) / pieces) + e.Outward * .41f;
                m.Box(at.X, -.236f, at.Y, length / pieces - .024f, .54f, .83f, c.Edge, yaw, .93f);
                m.Box(at.X, .041f, at.Y, length / pieces - .09f, .018f, .61f, c.Line, yaw, .98f);
            }
            m.Finish = Shapes.Surface.Solid;
            foreach (int side in Signs)
            {
                var p = (side < 0 ? e.A : e.B) + e.Outward * .15f;
                m.Box(p.X, .028f, p.Y, .42f, .056f, .42f, c.Accent, Pi4);
            }
            Beam(e.A + e.Outward * .19f, e.B + e.Outward * .19f, .009f, .055f, c.Accent);
        }
    }

    // Some courtyards are separated by just one metre of water. Never let
    // the opposite bank's roof or lamp occupy playable floor.
    static bool OutsideHalls(MapPlan plan, Vector2 q, float halfWidth, float halfDepth) =>
        !plan.Rects.Any(r => q.X + halfWidth > r.X0 && q.X - halfWidth < r.X1 &&
            q.Y + halfDepth > r.Y0 && q.Y - halfDepth < r.Y1);

    void DressHallEdges(MapPlan p, Battlefield f)
    {
        bool stone = f.Site is Site.SealedCourt or Site.Bridgehead or Site.SpiritMarket or Site.Sanctuary or Site.Stairway or Site.AgainstFlow;
        bool chain = f.Site is Site.SealedCourt or Site.AgainstFlow;
        foreach (var e in p.Edges)
        {
            Fence(e.A + e.Outward * .46f, e.B + e.Outward * .46f, stone, chain);
        }
        switch (f.Site)
        {
            case Site.Crossroads:
            case Site.LanternRow:
                foreach (var e in p.Edges)
                {
                    if (e.Outward.Y < -.5f && e.Length >= 5f)
                    {
                        int houses = Math.Max(1, (int)Round(e.Length / 6.2f));
                        for (int k = 0; k < houses; k++)
                        {
                            var q = e.A.Lerp(e.B, (k + .5f) / houses) + e.Outward * 2.7f;
                            float width = Min(5.15f, e.Length / houses * .9f);
                            if (OutsideHalls(p, q, width * .5f + .35f, 2.25f)) House(q.X, q.Y, width);
                        }
                    }
                    if (e.Outward.Y > -.5f) LampsAlong(p, e, 6.9f, 1.22f, .96f);
                }
                break;
            case Site.SealedCourt:
                foreach (var e in p.Edges)
                {
                    LampsAlong(p, e, 7.7f, 1.25f, 1f, i => i % 3 == 1 ? 1 : 0);
                    if (e.Length > 6f && e.AlongY) Banner(e.Center.X + e.Outward.X * 1.15f, e.Center.Y);
                }
                break;
            case Site.Bridgehead:
                foreach (var e in p.Edges)
                {
                    LampsAlong(p, e, 7.2f, 1.22f, 1.03f);
                    if (e.AlongY && e.Length > 9f)
                        for (int k = -1; k <= 1; k += 2)
                            Banner(e.Center.X + e.Outward.X * 1.04f, e.Center.Y + k * 3.9f);
                }
                ExpandWaterLights(p);
                break;
            case Site.Causeway:
                foreach (var e in p.Edges) LampsAlong(p, e, 6.5f, 1.22f, .95f);
                ExpandWaterLights(p);
                break;
            case Site.AgainstFlow:
                foreach (var e in p.Edges)
                {
                    LampsAlong(p, e, 7.3f, 1.22f, .99f);
                    if (e.AlongY && e.Length > 7f) Banner(e.Center.X + e.Outward.X * 1.18f, e.Center.Y);
                }
                ExpandWaterLights(p);
                break;
            case Site.SpiritMarket:
                foreach (var e in p.Edges) GhostLanternsAlong(p, e, 6.25f);
                break;
            case Site.Playhouse:
                foreach (var e in p.Edges)
                {
                    LampsAlong(p, e, 7.2f, 1.24f, 1.03f);
                    if (e.AlongY && e.Length > 8f)
                        for (int k = -1; k <= 1; k += 2)
                            Banner(e.Center.X + e.Outward.X * 1.1f, e.Center.Y + k * 3.6f);
                }
                DressStageCurtains(p);
                break;
            case Site.Stairway:
                GuardianGate(-26f - 2.65f);
                for (int i = 0; i < 4; i++) m.Box(0, -.08f + i * .085f, -26f - .5f - i * .4f, 24, .16f, .4f, 0x555975);
                foreach (var e in p.Edges)
                {
                    LampsAlong(p, e, 7.4f, 1.26f, 1.04f, i => i % 3 == 1 ? 1 : 0);
                    if (e.Length > 8f && e.AlongY) Banner(e.Center.X + e.Outward.X * 1.26f, e.Center.Y);
                }
                break;
            case Site.Sanctuary:
                Gate(0, -25f - 1.67f);
                for (int i = 0; i < 6; i++) m.Box(0, i * .168f, -25f - 1.02f - i * .54f, 10, .24f, .58f, 0x727f96);
                foreach (var e in p.Edges) LampsAlong(p, e, 7.8f, 1.36f, 1.03f, i => i % 2 == 0 ? 1 : 0);
                foreach (var r in p.Rects)
                {
                    if (r.Name is "西回廊" or "东回廊" or "北供台")
                        foreach (int side in Signs)
                        {
                            var q = new Vector2(r.Center.X + side * Min(r.Width * .32f, 4f), r.Y0 - 2.6f);
                            if (!OutsideHalls(p, q, 2, 2) || Abs(q.X) < 6) continue;
                            Tree(q.X, q.Y);
                        }
                }
                break;
        }
    }

    void LampsAlong(MapPlan p, MapEdge e, float spacing, float offset, float scale) => LampsAlong(p, e, spacing, offset, scale, _ => 0);

    void LampsAlong(MapPlan p, MapEdge e, float spacing, float offset, float scale, Func<int, int> mode)
    {
        int count = Math.Max(1, (int)Floor(e.Length / spacing));
        for (int i = 0; i < count; i++)
        {
            var q = e.A.Lerp(e.B, (i + .5f) / count) + e.Outward * offset;
            if (!OutsideHalls(p, q, .88f, .48f)) continue;
            int pick = mode(i);
            if (pick == 1) Brazier(q.X, q.Y);
            else if (pick == 2) Banner(q.X, q.Y);
            else LampPost(q.X, q.Y, scale * (i % 2 == 0 ? 1f : .93f));
        }
    }

    void ExpandedWaterLights(Vector2 p, int salt)
    {
        float s = .16f + (salt % 4) * .035f;
        var q = new Vector3(p.X + F(-.42f, .42f), 0, p.Y + F(-.34f, .34f));
        m.Band(q.X, -.53f, q.Z, s * 1.7f, .027f, 0x54747d, 18);
        m.Tube(q.X, -.56f, q.Z, s * .76f, s * 1.2f, .112f, 0xae3923, 6);
        m.Gem(q.X, -.39f, q.Z, s * .82f, .12f, 1, 0xff912d, 6);
        m.Tube(q.X, -.28f, q.Z, s * .34f, .015f, .16f, 0xffea91, 5);
        Lights.Add(new Vector3(q.X, -.23f, q.Z));
    }

    void ExpandWaterLights(MapPlan p)
    {
        int serial = 0;
        foreach (var e in p.Edges)
        {
            int count = (int)Floor(e.Length / 2.65f);
            for (int i = 0; i < count; i++)
            {
                var q = e.A.Lerp(e.B, (i + .5f) / count) + e.Outward * F(1.35f, 2.65f);
                ExpandedWaterLights(q, serial++);
            }
        }
    }

    void GhostLanternsAlong(MapPlan p, MapEdge e, float spacing)
    {
        int count = Math.Max(1, (int)Floor(e.Length / spacing));
        for (int i = 0; i < count; i++)
        {
            var q = e.A.Lerp(e.B, (i + .5f) / count) + e.Outward * 1.24f;
            if (!OutsideHalls(p, q, .42f, .42f)) continue;
            m.Tube(q.X, 0, q.Y, .14f, .11f, 2.72f, 0x413440);
            m.Box(q.X, 2.76f, q.Y, .78f, .11f, .13f, 0x98633e);
            m.Tube(q.X, 2.82f, q.Y, .13f, .04f, .32f, Gold, 6);
            GhostLight(new Vector3(q.X, 2.23f, q.Y), .32f);
        }
    }

    void DressStageCurtains(MapPlan p)
    {
        float back = -17.55f;
        m.Box(0, 1.46f, back - 1.12f, 27, 4.22f, .65f, 0x361430);
        m.Box(0, -.24f, back - .29f, 29, .37f, 2.24f, 0x70293b);
        for (int i = -3; i <= 3; i++) Spectator(new Vector2(i * 1.27f, back - .04f), .05f, Vector2.Down, i);
        foreach (int s in Signs) StageCurtain(back, s);
        foreach (int s in Signs)
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = s * 17.15f, z = back + 2.4f + i * 4.45f;
                m.Tube(x, 0, z, .27f, .21f, 3f, Red, 8);
                Lamp(x, 2.83f, z, 1.48f);
            }
        }
    }

    void BuildSolidModels(Node3D parent, MapPlan p, Battlefield f)
    {
        for (int i = 0; i < p.Walls.Length; i++)
        {
            var w = p.Walls[i];
            if (w.Model != Fixture.Wall)
            {
                StreetFixture(w, f.Site);
                continue;
            }
            var node = FieldModels.Wall();
            if (node == null) continue;
            node.Position = new Vector3(w.Center.X, 0, w.Center.Y);
            if (w.Depth > w.Width)
            {
                node.RotationDegrees = new Vector3(0, 90, 0);
                node.Scale = new Vector3(w.Depth / 4f, 1f, w.Width / .85f);
            }
            else node.Scale = new Vector3(w.Width / 4f, 1f, w.Depth / .85f);
            parent.AddChild(node);
        }
        for (int i = 0; i < p.Pillars.Length; i++)
        {
            var c = p.Pillars[i];
            var node = FieldModels.Pillar();
            if (node == null) continue;
            node.Position = new Vector3(c.Pos.X, 0, c.Pos.Y);
            node.RotationDegrees = new Vector3(0, 15 + i * 47, 0);
            float scale = c.Radius / .66f;
            node.Scale = new Vector3(scale, 1, scale);
            parent.AddChild(node);
        }
    }

    void BuildBreakables(Node3D parent, MapPlan p)
    {
        for (int i = 0; i < p.Breakables.Length; i++)
        {
            var spec = p.Breakables[i];
            var node = spec.Kind == BreakableKind.Crate ? FieldModels.Crate() : FieldModels.Barrel();
            if (node == null) continue;
            node.Name = $"{spec.Kind}-{i}";
            node.Position = new Vector3(spec.Pos.X, 0, spec.Pos.Y);
            // Crates keep their faces axis-aligned with the round collider and
            // footprint; barrels are rotationally symmetric and vary by yaw.
            node.RotationDegrees = spec.Kind == BreakableKind.Crate ? Vector3.Zero : new Vector3(0, (i * 53 % 360) - 180, 0);
            parent.AddChild(node);
            BreakableNodes.Add(node);
        }
    }
}

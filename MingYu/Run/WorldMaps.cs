using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

enum BreakableKind { Crate, Barrel }
readonly record struct BreakableSpec(BreakableKind Kind, Vector2 Pos);
readonly record struct MapRect(string Name, float X0, float Y0, float X1, float Y1)
{
    public float Width => X1 - X0;
    public float Depth => Y1 - Y0;
    public float Area => Width * Depth;
    public Vector2 Center => new((X0 + X1) * .5f, (Y0 + Y1) * .5f);
    public bool Contains(Vector2 p) => p.X >= X0 && p.X <= X1 && p.Y >= Y0 && p.Y <= Y1;
    public Vector2 Clamp(Vector2 p) => new(Math.Clamp(p.X, X0, X1), Math.Clamp(p.Y, Y0, Y1));
    public bool Overlaps(MapRect other) =>
        Math.Min(X1, other.X1) - Math.Max(X0, other.X0) > .001f &&
        Math.Min(Y1, other.Y1) - Math.Max(Y0, other.Y0) > .001f;
}

// Axis-aligned solid wall. Its rectangle is the blocking footprint, not merely
// the visible thickness of the stone cap.
enum Fixture { Wall, Tea, Masks, Cart, Lanterns, Brazier }
readonly record struct SolidWall(string Name, float X0, float Y0, float X1, float Y1, Fixture Model = Fixture.Wall)
{
    public float Width => X1 - X0;
    public float Depth => Y1 - Y0;
    public Vector2 Center => new((X0 + X1) * .5f, (Y0 + Y1) * .5f);
}

readonly record struct SolidPillar(Vector2 Pos, float Radius)
{
    public SolidPillar(float x, float y, float radius = .66f) : this(new Vector2(x, y), radius) { }
}

readonly record struct MapEdge(Vector2 A, Vector2 B, Vector2 Outward)
{
    public float Length => A.DistanceTo(B);
    public Vector2 Center => (A + B) * .5f;
    public bool AlongY => MathF.Abs(B.X - A.X) < .001f;
}

// Each expanded field is a union of thick axis-aligned rectangles. Rects touch
// along edges but never overlap, so their areas add exactly and the floor can
// be built per hall without double-drawing a shared seam.
sealed class MapPlan
{
    public Site Site;
    public MapRect[] Rects = [];
    public SolidWall[] Walls = [];
    public SolidPillar[] Pillars = [];
    public BreakableSpec[] Breakables = [];
    public Vector2[] Posts = [];
    public MapEdge[] Edges = [];
    public float MinX, MaxX, MinY, MaxY, Area;
    public MapPlan Furnish(SolidWall[] furniture, BreakableSpec[] cargo)
    {
        // The immutable floor/outline can be shared by both gallery entries.
        var copy = (MapPlan)MemberwiseClone();
        copy.Walls = [.. Walls, .. furniture];
        copy.Breakables = [.. Breakables, .. cargo];
        return copy;
    }
    public float Width => MaxX - MinX;
    public float Depth => MaxY - MinY;
    public Vector2 Center => new((MinX + MaxX) * .5f, (MinY + MaxY) * .5f);
    public bool Contains(Vector2 p)
    {
        for (int i = 0; i < Rects.Length; i++) if (Rects[i].Contains(p)) return true;
        return false;
    }

    public bool CircleHitsRect(Vector2 p, float radius, MapRect r)
    {
        float x = Math.Clamp(p.X, r.X0, r.X1), y = Math.Clamp(p.Y, r.Y0, r.Y1);
        return (p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y) < radius * radius;
    }

    public bool BlockedBySolid(Vector2 p, float radius)
    {
        foreach (var w in Walls)
            if (CircleHitsRect(p, radius, new MapRect("wall", w.X0, w.Y0, w.X1, w.Y1))) return true;
        foreach (var pillar in Pillars)
        {
            float reach = radius + pillar.Radius;
            if (p.DistanceSquaredTo(pillar.Pos) < reach * reach) return true;
        }
        return false;
    }

    public bool Free(Vector2 p, float radius) => Contains(p) && !BlockedBySolid(p, radius);

    public Vector2 ClampToRects(Vector2 p)
    {
        float best = float.PositiveInfinity;
        Vector2 result = p;
        foreach (var r in Rects)
        {
            var q = r.Clamp(p);
            float d = q.DistanceSquaredTo(p);
            if (d < best) { best = d; result = q; }
        }
        return result;
    }

    public Vector2 ClampFree(Vector2 p, float radius = 0)
    {
        if (Free(p, radius)) return p;
        var q = ClampToRects(p);
        if (Free(q, radius)) return q;
        // Solid interior: sample rings until a free point is found. This path
        // is only used for defensive resets/tests, never for normal movement.
        for (float step = .2f; step <= 12f; step += .2f)
        {
            for (int i = 0; i < 24; i++)
            {
                var c = q + Vector2.FromAngle(i * MathF.Tau / 24) * step;
                if (Free(c, radius)) return c;
            }
        }
        return q;
    }
}

static class WorldMaps
{
    static MapRect R(string name, float x0, float y0, float x1, float y1) => new(name, x0, y0, x1, y1);
    static SolidWall W(string name, float cx, float cy, float width, float height) =>
        new(name, cx - width * .5f, cy - height * .5f, cx + width * .5f, cy + height * .5f);
    static Vector2 P(float x, float y) => new(x, y);
    static readonly Dictionary<Site, MapPlan> Plans = Build();

    static readonly Dictionary<Site, MapPlan> Streets = Plans.ToDictionary(pair => pair.Key, pair => StreetProps.Place(pair.Value));
    public static MapPlan Get(Site site, bool furnished = false) =>
        (furnished ? Streets : Plans).TryGetValue(site, out var plan) ? plan : null;

    static Dictionary<Site, MapPlan> Build()
    {
        var all = new[]
        {
            new MapPlan
            {
                Site = Site.Crossroads,
                Rects = [
                    R("中心集市", -18, -10, 18, 10), R("西廊巷", -34, -5, -18, 10),
                    R("东廊巷", 18, -13, 34, 5), R("北香料巷", -10, -26, 18, -10),
                    R("南灯笼巷", -34, 10, -2, 26)
                ],
                Walls = [W("西市影壁", -11.5f, -2.5f, 4f, .9f), W("东市影壁", 10.5f, 4.5f, 4f, .9f)],
                Pillars = [new(-16.6f, -6.8f), new(16.4f, -7.2f), new(15.6f, 8.4f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-9.2f, 6.4f)), new(BreakableKind.Barrel, P(-8f, 6.8f)),
                    new(BreakableKind.Crate, P(11.4f, -6.6f)), new(BreakableKind.Barrel, P(24.6f, -9.2f)),
                    new(BreakableKind.Barrel, P(-30.2f, 5.3f))
                ],
                Posts = [P(-29, 7), P(4, -19), P(27, -5), P(-24, 18), P(12, 2)]
            },
            new MapPlan
            {
                Site = Site.LanternRow,
                Rects = [
                    R("灯下前庭", -16, -10, 16, 10), R("东长街", 16, -5, 36, 9),
                    R("西北折巷", -32, -15, -16, -1), R("北灯堂", -10, -24, 10, -10),
                    R("南货场", -16, 10, 8, 26), R("东南花灯巷", 8, 10, 28, 24)
                ],
                Walls = [W("西廊屏风", -9f, -4f, 4f, .9f), W("东廊屏风", 10.5f, -4f, 4f, .9f)],
                Pillars = [new(-13f, 6.4f), new(13f, 6.6f), new(29f, -1.2f), new(-27f, -11.2f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-23f, -8.8f)), new(BreakableKind.Barrel, P(-21.7f, -8.2f)),
                    new(BreakableKind.Crate, P(26f, -1.6f)), new(BreakableKind.Barrel, P(30.8f, 5.4f)),
                    new(BreakableKind.Crate, P(1.6f, 18.8f)), new(BreakableKind.Barrel, P(21.8f, 13.2f))
                ],
                Posts = [P(-8, 19), P(20.5f, 17.4f), P(32.2f, 1.8f), P(0, -19.5f), P(-26f, -6.6f), P(-11.4f, 5.8f)]
            },
            new MapPlan
            {
                Site = Site.SealedCourt,
                Rects = [
                    R("西封院", -32, -14, -12, 14), R("东封院", 12, -14, 32, 14),
                    R("中庭", -12, -9, 12, 9), R("北封门", -10, -22, 10, -9),
                    R("南封门", -10, 9, 10, 22)
                ],
                Walls = [W("西院残墙", -25f, 2.5f, 4f, .9f), W("东院残墙", 25f, -3.4f, 4f, .9f)],
                Pillars = [new(-20.5f, -8.2f), new(-20.5f, 8.2f), new(20.5f, -8.2f), new(20.5f, 8.2f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-28.4f, -10.4f)), new(BreakableKind.Barrel, P(-27.2f, -9.8f)),
                    new(BreakableKind.Crate, P(28.2f, 10.3f)), new(BreakableKind.Barrel, P(-15.6f, 12.5f)),
                    new(BreakableKind.Barrel, P(-4.6f, -18.8f)), new(BreakableKind.Crate, P(4.6f, 18.4f))
                ],
                Posts = [P(-23, -10.6f), P(23, 11.5f), P(4, -18.2f), P(-4, 18.4f), P(-14.4f, 11), P(14.4f, -11)]
            },
            new MapPlan
            {
                Site = Site.Bridgehead,
                Rects = [
                    R("北桥头", -24, -32, 24, -12), R("南桥头", -26, 12, 26, 32),
                    R("中央桥面", -8, -12, 8, 12), R("西水埠", -32, -7, -8, 7),
                    R("东水埠", 8, -7, 32, 7)
                ],
                Walls = [W("北岸石墙", -15f, -25.8f, 4f, .9f), W("南岸石墙", 15f, 24.6f, 4f, .9f)],
                Pillars = [new(-20.6f, -16.6f), new(20.6f, -16.6f), new(-21.8f, 18.4f), new(21.8f, 18.4f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-3f, -19f)), new(BreakableKind.Barrel, P(-4.3f, -19.2f)),
                    new(BreakableKind.Crate, P(-25.6f, -4f)), new(BreakableKind.Barrel, P(-25.2f, 3.4f)),
                    new(BreakableKind.Crate, P(24.8f, -3.8f)), new(BreakableKind.Barrel, P(25.4f, 3.6f)),
                    new(BreakableKind.Crate, P(10.4f, 18.8f)), new(BreakableKind.Barrel, P(11.8f, 19.4f))
                ],
                Posts = [P(-15, -28.2f), P(19, -22.4f), P(-25, 1), P(25.8f, -1.4f), P(-18, 27.2f), P(18, 27.2f)]
            },
            new MapPlan
            {
                Site = Site.Causeway,
                Rects = [
                    R("北栈台", -20, -28, 20, -10), R("中段栈道", -8, -10, 8, 8),
                    R("南栈厅", -30, 8, 8, 24), R("东栈台", 8, 0, 28, 24),
                    R("西回廊", -30, -8, -8, 8)
                ],
                Walls = [W("北台西墙", -13f, -20f, 4f, .9f), W("北台东墙", 13f, -20f, 4f, .9f)],
                Pillars = [new(-17.2f, -13.4f), new(17.2f, -13.4f), new(-25f, 14.8f), new(22.8f, 19.2f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-12.4f, -24.6f)), new(BreakableKind.Barrel, P(-13.7f, -25.2f)),
                    new(BreakableKind.Crate, P(19.4f, 6.8f)), new(BreakableKind.Barrel, P(22.4f, 8.8f)),
                    new(BreakableKind.Crate, P(-26.4f, 20.8f)), new(BreakableKind.Barrel, P(-18.4f, 2.8f))
                ],
                Posts = [P(-16, -25), P(15, -24.5f), P(-24, 1), P(-23, 18.8f), P(23, 17.8f), P(2, 20)]
            },
            new MapPlan
            {
                Site = Site.AgainstFlow,
                Rects = [
                    R("西北高台", -32, -24, 6, -8), R("中庭", -16, -8, 22, 8),
                    R("东南长街", 0, 8, 34, 24), R("西侧院", -34, -8, -16, 8),
                    R("东侧院", 22, -8, 34, 8), R("北悬廊", 6, -22, 24, -8)
                ],
                Walls = [W("西北石墙", -20f, -16f, 4f, .9f), W("东南石墙", 18f, 17.2f, 4f, .9f)],
                Pillars = [new(-10.8f, -5.4f), new(14.8f, 5.2f), new(-27.8f, .2f), new(28f, .4f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-27f, -20.4f)), new(BreakableKind.Barrel, P(-27.2f, -18.8f)),
                    new(BreakableKind.Crate, P(17f, -18.4f)), new(BreakableKind.Barrel, P(18.4f, -19.2f)),
                    new(BreakableKind.Crate, P(28.2f, 19.2f)), new(BreakableKind.Barrel, P(-28.2f, 4.4f)),
                    new(BreakableKind.Barrel, P(27.4f, 3.4f))
                ],
                Posts = [P(-25, -13), P(11, -18.2f), P(-12, 3), P(-29, -4), P(28, -3), P(14, 16.4f), P(28.4f, 13.4f)]
            },
            new MapPlan
            {
                Site = Site.SpiritMarket,
                Rects = [
                    R("北灯街", -28, -16, 28, -2), R("西灯院", -28, -2, -10, 20),
                    R("中灯院", -9, -2, 9, 24), R("东灯院", 10, -2, 28, 20),
                    R("北祠", -10, -30, 10, -16)
                ],
                Walls = [W("灯街西屏", -20f, -9.8f, 4f, .9f), W("灯街东屏", 20f, -9.8f, 4f, .9f)],
                Pillars = [new(-25.2f, 16.2f), new(25.2f, 16.2f), new(-12.4f, -6.8f), new(12.4f, -6.8f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-10.4f, -5.2f)), new(BreakableKind.Barrel, P(-11.2f, -4.2f)),
                    new(BreakableKind.Crate, P(11.4f, -5.2f)), new(BreakableKind.Barrel, P(5.2f, -25.2f)),
                    new(BreakableKind.Barrel, P(-24.2f, 18.2f)), new(BreakableKind.Crate, P(23.2f, 17.8f))
                ],
                Posts = [P(0, -26.4f), P(-24, -12), P(-21.6f, 3), P(0, 20.4f), P(21.6f, 3), P(24, 16), P(24, -12)]
            },
            new MapPlan
            {
                Site = Site.Playhouse,
                Rects = [
                    R("戏台正厅", -13, -5, 13, 11), R("后台", -16, -18, 16, -5),
                    R("西观廊", -28, 0, -13, 12), R("东观廊", 13, 0, 28, 12),
                    R("乐池", -10, 11, 10, 24)
                ],
                Walls = [W("西廊花墙", -23f, 9.6f, 4f, .9f), W("东廊花墙", 23f, 9.6f, 4f, .9f)],
                Pillars = [new(-12f, -2.8f), new(12f, -2.8f), new(-19f, 2.2f), new(19f, 2.2f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-11.2f, -15.8f)), new(BreakableKind.Barrel, P(-12.4f, -15.2f)),
                    new(BreakableKind.Crate, P(-23f, 1.6f)), new(BreakableKind.Barrel, P(23.4f, 7.2f)),
                    new(BreakableKind.Crate, P(-8.8f, 22.2f)), new(BreakableKind.Barrel, P(-7.4f, 22.3f))
                ],
                Posts = [P(0, -12), P(-11.5f, -13.5f), P(11.5f, -13.5f), P(-21, 5), P(21, 5), P(-6, 19), P(6, 19)]
            },
            new MapPlan
            {
                Site = Site.Stairway,
                Rects = [
                    R("下阶广场", -24, 10, 24, 29), R("中阶平台", -20, -6, 20, 10),
                    R("上阶山门", -14, -26, 14, -6), R("西侧步道", -36, -2, -24, 22),
                    R("东侧步道", 24, -2, 36, 22), R("西悬廊", -32, -22, -14, -6),
                    R("东悬廊", 14, -22, 32, -6)
                ],
                Walls = [W("中阶西墙", -12f, -2f, 4f, .9f), W("中阶东墙", 12f, -2f, 4f, .9f)],
                Pillars = [new(-18.2f, 14.2f), new(18.2f, 14.2f), new(-10.4f, -21.4f), new(10.4f, -21.4f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-31, 14f)), new(BreakableKind.Barrel, P(-31.2f, 16.3f)),
                    new(BreakableKind.Crate, P(31, 14f)), new(BreakableKind.Barrel, P(31.2f, 16.3f)),
                    new(BreakableKind.Crate, P(-25.8f, -12.2f)), new(BreakableKind.Barrel, P(25.8f, -12.2f)),
                    new(BreakableKind.Barrel, P(-12.4f, 21f))
                ],
                Posts = [P(0, 25.2f), P(-19.8f, 21.4f), P(19.8f, 21.4f), P(-30.2f, 8f), P(30.2f, 8f),
                    P(-22.4f, -14.2f), P(22.4f, -14.2f), P(0, -22.6f)]
            },
            new MapPlan
            {
                Site = Site.Sanctuary,
                Rects = [
                    R("中央佛坪", -16, -11, 16, 11), R("北供台", -12, -25, 12, -11),
                    R("西回廊", -30, -8, -16, 8), R("东回廊", 16, -8, 30, 8),
                    R("南阶", -12, 11, 12, 23)
                ],
                Walls = [W("西廊石墙", -23f, -5.6f, 4f, .9f), W("东廊石墙", 23f, 5.6f, 4f, .9f)],
                Pillars = [new(-11f, -6.5f, .68f), new(-11f, 6.5f, .68f), new(11f, -6.5f, .68f), new(11f, 6.5f, .68f)],
                Breakables = [
                    new(BreakableKind.Crate, P(-8f, -19f)), new(BreakableKind.Barrel, P(8f, -19f)),
                    new(BreakableKind.Crate, P(-24.4f, 5f)), new(BreakableKind.Barrel, P(-23.2f, 5.4f)),
                    new(BreakableKind.Crate, P(24.4f, -5f)), new(BreakableKind.Barrel, P(23.2f, -5.4f)),
                    new(BreakableKind.Crate, P(-8.4f, 18.4f)), new(BreakableKind.Barrel, P(8.4f, 18.4f))
                ],
                Posts = [P(0, -21.4f), P(-24.2f, 0), P(24.2f, 0), P(0, 19.2f)]
            }
        };
        var result = new Dictionary<Site, MapPlan>();
        foreach (var plan in all)
        {
            float minX = float.PositiveInfinity, maxX = float.NegativeInfinity;
            float minY = float.PositiveInfinity, maxY = float.NegativeInfinity;
            float area = 0;
            foreach (var r in plan.Rects)
            {
                minX = MathF.Min(minX, r.X0); maxX = MathF.Max(maxX, r.X1);
                minY = MathF.Min(minY, r.Y0); maxY = MathF.Max(maxY, r.Y1);
                area += r.Area;
            }
            plan.MinX = minX; plan.MaxX = maxX; plan.MinY = minY; plan.MaxY = maxY; plan.Area = area;
            plan.Edges = Boundary(plan);
            result.Add(plan.Site, plan);
        }
        return result;
    }

    // Walk the coordinate-compressed occupancy grid and merge exposed sides
    // into long straight boundary edges. These are the visible outer kerbs
    // and the source for garden rails, lamps and facade placement.
    static MapEdge[] Boundary(MapPlan plan)
    {
        float[] xs = plan.Rects.SelectMany(r => new[] { r.X0, r.X1 }).Distinct().OrderBy(x => x).ToArray();
        float[] ys = plan.Rects.SelectMany(r => new[] { r.Y0, r.Y1 }).Distinct().OrderBy(y => y).ToArray();
        int cols = xs.Length - 1, rows = ys.Length - 1;
        bool At(int i, int j, float x, float y) =>
            i >= 0 && i < cols && j >= 0 && j < rows && plan.Contains(new Vector2(x, y));
        bool Cell(int i, int j) => i >= 0 && i < cols && j >= 0 && j < rows &&
            At(i, j, (xs[i] + xs[i + 1]) * .5f, (ys[j] + ys[j + 1]) * .5f);
        var edges = new List<MapEdge>();
        // Horizontal exposed sides (merge consecutive columns).
        for (int j = 0; j <= rows; j++)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int outward = pass == 0 ? -1 : 1; // north or south
                int insideRow = pass == 0 ? j : j - 1;
                int outsideRow = pass == 0 ? j - 1 : j;
                for (int i = 0; i < cols;)
                {
                    if (!Cell(i, insideRow) || Cell(i, outsideRow)) { i++; continue; }
                    int start = i;
                    while (i < cols && Cell(i, insideRow) && !Cell(i, outsideRow)) i++;
                    float y = ys[j];
                    Vector2 a = new(xs[start], y), b = new(xs[i], y);
                    edges.Add(new MapEdge(outward < 0 ? b : a, outward < 0 ? a : b, new Vector2(0, outward)));
                }
            }
        }
        // Vertical exposed sides (merge consecutive rows).
        for (int i = 0; i <= cols; i++)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int outward = pass == 0 ? -1 : 1; // west or east
                int insideCol = pass == 0 ? i : i - 1;
                int outsideCol = pass == 0 ? i - 1 : i;
                for (int j = 0; j < rows;)
                {
                    if (!Cell(insideCol, j) || Cell(outsideCol, j)) { j++; continue; }
                    int start = j;
                    while (j < rows && Cell(insideCol, j) && !Cell(outsideCol, j)) j++;
                    float x = xs[i];
                    Vector2 a = new(x, ys[start]), b = new(x, ys[j]);
                    edges.Add(new MapEdge(outward < 0 ? b : a, outward < 0 ? a : b, new Vector2(outward, 0)));
                }
            }
        }
        return edges.ToArray();
    }
}

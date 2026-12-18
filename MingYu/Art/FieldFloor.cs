using Godot;
using System;
using static System.MathF;
using static Figure;

// Ground details stay below the combat shadows. All marks are in world units
// so the floor reads as movement reference even when only its middle is visible.
internal sealed partial class Arena
{
    readonly record struct Palette(int Tile, int Line, int Accent, int Edge, int Water);
    static Palette Colors(Site site) => site switch
    {
        Site.Crossroads => new(0xfffaff, 0x314052, 0xa78b5c, 0x596474, 0x132031),
        Site.LanternRow => new(0xffe7eb, 0x353345, 0xb48752, 0x675766, 0x281d32),
        Site.SealedCourt => new(0x574b63, 0x402e45, 0xae6c4c, 0x805059, 0x211e32),
        Site.Bridgehead => new(0x40626a, 0x29484f, 0x9a8254, 0x84969a, 0x13394b),
        Site.Causeway => new(0x725047, 0x4b3535, 0xb78450, 0x825649, 0x164759),
        Site.AgainstFlow => new(0x36495e, 0x273948, 0x988167, 0x7f7471, 0x1f2943),
        Site.SpiritMarket => new(0x24525a, 0x15363d, 0x669d85, 0x446568, 0x102034),
        Site.Playhouse => new(0x703f44, 0x482735, 0xc58e53, 0x884438, 0x25132b),
        Site.Stairway => new(0x474a61, 0x2d2c43, 0xb88044, 0x6f7186, 0x1f1b32),
        _ => new(0x3b496b, 0x293957, 0xa08a63, 0x8594ae, 0x253452)
    };

    void BuildField(Node3D parent, Battlefield field)
    {
        var colors = Colors(field.Site);
        float x = field.X, z = field.Z;
        m.Finish = Shapes.Surface.Canal;
        m.Box(0, -.7f, 0, field.Width + 22, .2f, field.Depth + 22, colors.Water);
        m.Finish = Shapes.Surface.Solid;
        var edge = field.Outline();
        for (int i = 0; i < edge.Length; i++)
        {
            var a = edge[i]; var b = edge[(i + 1) % edge.Length];
            var n = (b - a).Orthogonal().Normalized();
            m.Tri(W(a, -.018f), W(b, -.018f), W(Vector2.Zero, -.018f), colors.Line, .91f);
            m.Quad(W(a), W(b), W(b + n * .84f), W(a + n * .84f), colors.Line);
            int count = (int)Ceiling(a.DistanceTo(b) / 1.36f);
            if (field.Site is Site.Crossroads or Site.LanternRow) m.Finish = Shapes.Surface.Carving;
            for (int j = 0; j < count; j++)
            {
                Vector2 at = a.Lerp(b, (j + .5f) / count) + n * .41f;
                m.Box(at.X, -.236f, at.Y, a.DistanceTo(b) / count - .023f, .54f, .83f,
                    colors.Edge, (b - a).Angle(), F(.91f, 1.1f));
            }
            m.Finish = Shapes.Surface.Solid;
            m.Box(a.X + n.X * .28f, .03f, a.Y + n.Y * .28f, .78f, .055f, .78f, colors.Edge, Pi4);
            m.Box(a.X + n.X * .28f, .061f, a.Y + n.Y * .28f, .46f, .02f, .46f, colors.Accent, Pi4);
            Beam(a - n * .14f, b - n * .14f, .012f, .074f, colors.Accent);
            Beam(a - n * .26f, b - n * .26f, .011f, .028f, colors.Line);
        }
        Pave(field, colors);
        Inlays(field, colors);
        for (int i = 0; i < field.Width * field.Depth * .56f; i++)
        {
            Vector2 q = new(F(-x, x), F(-z, z));
            if (q != field.Limit(q) || q.LengthSquared() < 38 && i % 4 != 0) continue;
            if (field.Site is Site.Crossroads or Site.LanternRow or Site.Bridgehead or Site.SealedCourt)
            {
                if (i % 3 == 0 || Abs(q.X) > x - 2.5f || q.Y < -z + 2.5f)
                    RedMaple(q, F(0, Tau), F(.066f, .208f));
                continue;
            }
            float s = F(.035f, .131f), a = F(0, Tau);
            int tint = i % 3 == 0 ? 0xbf6c32 : field.Site is Site.Sanctuary or Site.Bridgehead ? 0xb6a073 : 0xa23227;
            var u = Vector2.FromAngle(a) * s; var v = u.Orthogonal() * .5f;
            m.Tri(W(q - u, .021f), W(q + v, .022f), W(q + u, .024f), tint);
            m.Tri(W(q - u, .021f), W(q - v, .021f), W(q + u, .024f), tint, .76f);
        }
        // Ground receives shadows, but tiny grout lines shouldn't cast them.
        Shapes.Attach(parent, m.Bake(), shadow: false);
        m = new();
        Surroundings(field);
    }

    void Beam(Vector2 a, Vector2 b, float y, float width, int color)
    {
        Vector2 d = (b - a).Orthogonal().Normalized() * (width * .5f);
        m.Quad(W(a - d, y), W(b - d, y), W(b + d, y), W(a + d, y), color);
    }

    void Pave(Battlefield f, Palette c)
    {
        bool boards = f.Site is Site.Causeway or Site.Playhouse;
        if (!boards && f.Site != Site.Sanctuary)
        {
            var edge = f.Outline();
            int tone = f.Site switch
            {
                Site.SpiritMarket => 0xa9ede6, Site.AgainstFlow => 0xcedaf8,
                Site.SealedCourt => 0xffcee7, Site.Stairway => 0xd8cbdc,
                Site.LanternRow => 0xffe6d2, _ => 0xffffff
            };
            m.Finish = Shapes.Surface.Slate;
            for (int i = 0; i < edge.Length; i++)
                m.Tri(W(edge[i]), W(edge[(i + 1) % edge.Length]), Vector3.Zero, tone);
            m.Finish = Shapes.Surface.Solid;
            return;
        }
        float step = boards ? .63f : 1.08f;
        float length = boards ? 4.8f : 1.98f;
        int rows = (int)Ceiling(f.Depth / step);
        step = f.Depth / rows;
        for (int j = 0; j < rows; j++)
        {
            float z = -f.Z + (j + .5f) * step;
            for (float x = -f.X - j % 2 * length * .5f; x < f.X - .025f; x += length)
            {
                float from = Max(x, -f.X) + .012f, to = Min(x + length, f.X) - .012f;
                if (to - from <= .023f) continue;
                float mid = (from + to) / 2;
                float d = Min(f.X - Abs(mid), f.Z - Abs(z));
                float tint = F(.946f, 1.042f) * (.74f + .26f * Mathf.SmoothStep(0, 4.7f, d));
                if (f.Site == Site.Playhouse && Abs(mid) > 10) tint *= .79f;
                if (boards) m.Finish = Shapes.Surface.Plank;
                Tile(from, to, z, step * .5f - .012f, f, c.Tile, tint);
                m.Finish = Shapes.Surface.Solid;
                if (boards && d > 1.6f)
                {
                    m.Box(from + .112f, .002f, z, .064f, .002f, .061f, c.Line);
                    m.Box(mid, .002f, z + .14f, (to - from) * F(.37f, .83f), .002f, .024f, c.Tile, 0, tint * .86f);
                }
                else if (rng.Next(10) == 0 && d > 2.3f)
                    m.Box(mid, .002f, z - .19f, .42f, .002f, .018f, c.Line, F(-.63f, .63f));
            }
        }
    }

    // Clip only those tiles touching a bevel, leaving crisp silhouettes
    // against the canal. No separate collision mesh is needed.
    void Tile(float x0, float x1, float z, float dz, Battlefield f, int color, float tint)
    {
        if (f.Cut == 0 || Max(Abs(x0), Abs(x1)) + Abs(z) + dz <= f.X + f.Z - f.Cut)
        {
            m.Quad(new(x0, 0, z - dz), new(x1, 0, z - dz), new(x1, 0, z + dz), new(x0, 0, z + dz), color, tint);
            return;
        }
        Span<Vector2> rect = stackalloc Vector2[] { new(x0, z - dz), new(x1, z - dz), new(x1, z + dz), new(x0, z + dz) };
        Span<Vector2> poly = stackalloc Vector2[6];
        Vector2 axis = new(Sign(x0 + x1), Sign(z));
        int n = 0;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = rect[i], b = rect[(i + 1) % 4];
            float da = a.Dot(axis) - (f.X + f.Z - f.Cut), db = b.Dot(axis) - (f.X + f.Z - f.Cut);
            if (da <= 0) poly[n++] = a;
            if (da * db < 0) poly[n++] = a.Lerp(b, da / (da - db));
        }
        for (int i = 1; i + 1 < n; i++) m.Tri(W(poly[0]), W(poly[i]), W(poly[i + 1]), color, tint);
    }
}

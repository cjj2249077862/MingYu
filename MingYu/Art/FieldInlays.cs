using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void Inlays(Battlefield f, Palette c)
    {
        void Lanes(bool across, float start, float half)
        {
            float end = (across ? f.X : f.Z) - .6f;
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 run = across ? Vector2.Right * side : Vector2.Down * side;
                foreach (int row in new[] { -1, 1 })
                {
                    Vector2 span = run.Orthogonal() * row;
                    Vector2 a = span * half;
                    Beam(a + run * start, a + run * end, .005f, .225f, c.Line);
                    Beam(a + run * start, a + run * end, .007f, .04f, c.Accent);
                    for (float i = start + .58f; i < end - .25f; i += 2.6f)
                    {
                        var p = a + run * i;
                        m.Box(p.X, .008f, p.Y, .38f, .002f, .38f, c.Line, Pi4);
                        m.Box(p.X, .01f, p.Y, .19f, .002f, .19f, c.Accent, Pi4);
                    }
                }
            }
        }

        switch (f.Site)
        {
            case Site.SpiritMarket: LanternStones(f, c); break;
            case Site.Playhouse: PaintedStage(f, c); break;
            case Site.Stairway: StairCarpet(f, c); break;
            case Site.Crossroads:
            case Site.LanternRow:
                MarketPaving(f);
                break;
            case Site.SealedCourt:
                for (int j = 0; j < 4; j++)
                {
                    float r = 3.8f + j * .25f;
                    m.Band(0, .007f, 0, r, j == 0 ? .19f : .069f, j == 2 ? c.Accent : c.Line, 8);
                }
                Lotus(Vector2.Zero, 2.76f, 4, c);
                for (int i = 0; i < 8; i++)
                {
                    var u = Vector2.FromAngle(i * Pi4);
                    for (float r = 5.18f; r < 9.85f; r += 1.23f)
                    {
                        var q = u * r;
                        m.Band(q.X, .006f, q.Y, .49f, .125f, c.Line, 8);
                        Beam(q - u * .86f, q - u * .25f, .01f, .13f, c.Accent);
                    }
                }
                break;
            case Site.Bridgehead:
                Lanes(false, 4, 3.15f); Lanes(true, 4, 3.15f);
                m.Band(0, .006f, 0, 5.05f, .21f, c.Line, 72);
                m.Band(0, .009f, 0, 5.12f, .046f, c.Accent, 72);
                Lotus(Vector2.Zero, 4.53f, 12, c);
                for (int i = 0; i < 4; i++)
                {
                    var dir = Vector2.FromAngle((i * 2 + 1) * Pi4);
                    Mooring(dir * 8.65f, c);
                }
                break;
            case Site.Causeway:
                Lanes(false, 0, 4.18f); Lanes(false, 0, 8.93f);
                for (int j = -1; j <= 1; j++)
                {
                    Beam(new(-11.5f, j * 9), new(11.5f, j * 9), .005f, .374f, c.Line);
                    Mooring(new(0, j * 9), c);
                }
                break;
            case Site.AgainstFlow:
                var dirFlow = new Vector2(1.28f, 1).Normalized();
                for (int k = -5; k <= 5; k++)
                {
                    Vector2 u = dirFlow * (k * 2.53f);
                    foreach (int sign in new[] { -1, 1 })
                    {
                        var t = dirFlow.Orthogonal() * sign;
                        var start = u - dirFlow * .9f;
                        var end = u + t * 2.77f + dirFlow * .89f;
                        Beam(start, end, .006f, .29f, c.Line);
                        Beam(start, end, .009f, .049f, c.Accent);
                        var tip = u + t * 3.48f;
                        m.Box(tip.X, .01f, tip.Y, .42f, .003f, .42f, c.Line, dirFlow.Angle());
                    }
                }
                Mooring(new(-8, 4), c); Mooring(new(8, -4), c);
                break;
            case Site.Sanctuary:
                Lotus(Vector2.Zero, 5.6f, 16, c);
                for (int i = 0; i < 8; i++)
                {
                    var dir = Vector2.FromAngle(i * Pi4);
                    for (int j = 0; j < 3; j++)
                    {
                        float r = 6.19f + j * .32f;
                        Beam(dir * r - dir.Orthogonal() * .67f, dir * r + dir.Orthogonal() * .67f,
                            .008f, .15f, (i >> j & 1) == 0 ? c.Line : c.Accent);
                    }
                }
                break;
        }
    }

    void Mooring(Vector2 p, Palette c)
    {
        m.Tube(p.X, .006f, p.Y, 1.37f, 1.37f, .002f, c.Line, 12);
        m.Band(p.X, .012f, p.Y, 1.04f, .066f, c.Accent, 12);
        m.Band(p.X, .013f, p.Y, .31f, .15f, c.Accent, 8);
        for (int i = 0; i < 8; i++)
        {
            var q = p + Vector2.FromAngle(i * Pi4) * .765f;
            m.Box(q.X, .013f, q.Y, .184f, .002f, .184f, c.Accent, (i + 1) * Pi4);
        }
    }

    void Lotus(Vector2 p, float r, int petals, Palette c)
    {
        m.Band(p.X, .008f, p.Y, r * .975f, r * .032f, c.Line, 64);
        m.Band(p.X, .009f, p.Y, r * 1.025f, .038f, c.Accent, 64);
        m.Band(p.X, .01f, p.Y, r * .32f, .08f, c.Accent, 40);
        m.Band(p.X, .009f, p.Y, r * .284f, .04f, c.Line, 40);
        for (int i = 0; i < petals; i++)
        {
            var u = Vector2.FromAngle(i * Tau / petals) * r;
            Vector2 a = p + u * .355f, tip = p + u * .887f;
            Vector2 mid = p + u * .666f, wing = u.Orthogonal() * (1.38f / petals);
            m.Tri(W(a, .008f), W(mid + wing, .008f), W(tip, .008f), c.Line, .98f);
            m.Tri(W(a, .008f), W(mid - wing, .008f), W(tip, .008f), c.Line, 1.19f);
            Beam(mid + wing, tip, .011f, .034f, c.Accent);
            Beam(mid - wing, tip, .011f, .034f, c.Accent);
            var gem = p + u * .979f;
            m.Box(gem.X, .012f, gem.Y, .241f, .002f, .241f, c.Accent, u.Angle() + Pi4);
        }
    }
}

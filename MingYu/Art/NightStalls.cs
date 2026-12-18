using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void LanternStones(Battlefield f, Palette c)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            foreach (float z in new[] { 3.77f, 4.19f, 7.86f })
            {
                var v = new Vector2(f.X - .5f, z * side);
                Beam(v, new(-v.X, v.Y), .004f, .11f, c.Line);
                Beam(v, new(-v.X, v.Y), .006f, .026f, c.Accent);
            }
            for (float x = -15; x <= 15; x += 3)
            {
                float z = side * 5.83f;
                m.Medallion(new(x, .009f, z), .765f, false, 0x94d7c1);
            }
        }

        foreach (var p in LanternRite.Shrines)
        {
            m.Medallion(W(p, .009f), 2.48f, false, 0x99ffda);
            m.Band(p.X, .011f, p.Y, 2.37f, .06f, c.Accent, 48);
        }
    }

    void GhostLight(Vector3 v, float r)
    {
        float x = v.X, y = v.Y, z = v.Z;
        m.Gem(x, y, z, r, r * 1.36f, 1, 0x16b69a, 8);
        m.Tube(x, y - r * .63f, z, r, r, r * 1.22f, 0x7fffc6, 8);
        m.Tube(x, y - r * 1.31f, z, r * .69f, r * .8f, r * .38f, 0x9d784b);
        m.Tube(x, y + r, z, r * .78f, r * .6f, r * .31f, Roof);
        m.Rod(v - Vector3.Up * r, v - Vector3.Up * (2.21f * r), .034f, .071f, 0x288679);
        Lights.Add(v);
    }

    void NightStalls(Battlefield f)
    {
        const int post = 0x413440;
        float rear = -f.Z - 1.08f;
        for (int i = -3; i <= 3; i++)
        {
            float x = i * 5.91f;
            float w = 2.83f;
            m.Box(x, 1.15f, rear - 1.78f, 5.84f, 3.81f, 2.86f, post);
            m.Panel(new(x - w, 3.08f, rear - .278f), new(x + w, 3.08f, rear - .278f),
                new(x + w, .24f, rear + .06f), new(x - w, .24f, rear + .06f),
                i % 2 == 0 ? new(.506f, .008f, .485f, .482f) : new Rect2(.006f, .506f, .484f, .49f), .79f);
            foreach (int s in Sides) LacquerPost(x + s * 2.81f, rear + .133f, 3.23f);
            m.Box(x, .36f, rear + .238f, 5.75f, .156f, .67f, 0x685044);
            StreetTileRoof(x, rear - 1.6f, 3.32f, 5.96f, 4.32f, false);
            for (int k = -1; k <= 1; k++)
            {
                float u = x + k * 1.6f;
                float y = 1.38f + .43f * Abs(k);
                m.Rod(new(u, 3.29f, rear + .52f), new(u, y, rear + .52f), .026f, .026f, Gold);
                PaperLight(u, y, rear + .52f, 1.039f);
            }
        }
        Fence(new(-f.X, f.Z + 1.75f), new(f.X, f.Z + 1.75f), true, false);
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * (f.X + 1.13f);
            Fence(new(x, -f.Z), new(x, f.Z + 1.76f), true, false);
            for (int j = -2; j <= 2; j++)
            {
                float z = j * 4.38f;
                m.Tube(x, 0, z, .14f, .095f, 3.27f, post);
                m.Box(x, 3.28f, z, 1.98f, .13f, .14f, 0xb37743);
                m.Tube(x, 3.32f, z, .14f, 0, .39f, Gold);
                for (int k = -1; k <= 1; k += 2)
                {
                    m.Rod(new(x + k * .67f, 3.2f, z), new(x + k * .67f, 2.41f, z), .021f, .031f, Gold);
                    GhostLight(new(x + k * .67f, 2.23f, z), .33f);
                }
                for (int k = 0; k < 3; k++)
                {
                    var q = new Vector3(x + F(1.3f, 4.7f) * side, -.17f, z + F(-1.85f, 1.85f));
                    m.Band(q.X, -.574f, q.Z, .61f, .028f, 0x267969, 16);
                    GhostLight(q, .23f);
                }
            }
        }
    }
}

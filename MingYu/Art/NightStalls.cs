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
                m.Band(x, .009f, z, .6f, .076f, c.Line, 8);
                m.Box(x, .011f, z, .53f, .002f, .53f, c.Accent, Pi4, .73f);
                m.Box(x, .014f, z, .32f, .002f, .32f, c.Line, Pi4);
            }
        }

        foreach (var p in LanternRite.Shrines)
        {
            m.Tube(p.X, .007f, p.Y, 2.49f, 2.49f, .002f, c.Line, 12);
            m.Band(p.X, .011f, p.Y, 2.29f, .091f, c.Accent, 12);
            m.Band(p.X, .012f, p.Y, 1.56f, .047f, 0x368e82, 12);
            for (int i = 0; i < 12; i++)
            {
                float yaw = Tau * i / 12;
                var v = p + Vector2.FromAngle(yaw) * 1.94f;
                m.Box(v.X, .012f, v.Y, .3f, .002f, .3f, 0x409c89, yaw + Pi4);
            }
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
            m.Box(x, .88f, rear - 1.78f, 5.84f, 2.91f, 2.86f, post);
            m.Box(x, 1.42f, rear - .28f, 4.82f, 1.6f, .22f, 0x348678);
            for (int k = -5; k <= 5; k++) m.Box(x + k * .43f, 1.46f, rear - .09f, .099f, 2, .24f, Roof);
            m.Box(x, .54f, rear, 5.75f, .23f, .67f, 0x685044);
            RoofTop(x, rear - 1.6f, 2.43f, 6, 4.12f);
            for (int k = -1; k <= 1; k++)
            {
                float u = x + k * 1.6f;
                float y = 1.38f + .43f * Abs(k);
                m.Rod(new(u, 2.68f, rear + .52f), new(u, y, rear + .52f), .026f, .026f, Gold);
                GhostLight(new(u, y, rear + .52f), .37f);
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

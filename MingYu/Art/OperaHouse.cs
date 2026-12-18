using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void PaintedStage(Battlefield f, Palette c)
    {
        m.Tube(0, .004f, 0, 6.84f, 6.84f, .001f, 0x5c2d40, 48);
        Lotus(Vector2.Zero, 6.46f, 14, c);
        m.Band(0, .013f, 0, 6.54f, .085f, c.Accent, 48);
        m.Band(0, .015f, 0, 6.78f, .081f, c.Line, 48);
        foreach (int sign in new[] { -1, 1 })
        {
            float z = sign * 7.15f, x = sign * 10.56f;
            m.Box(x, .008f, 0, .45f, .003f, 15, c.Line);
            m.Box(x, .011f, 0, .052f, .002f, 15, c.Accent);
            m.Box(0, .008f, z, 21.12f, .003f, .45f, c.Line);
            m.Box(0, .011f, z, 21.12f, .002f, .065f, c.Accent);
            for (int i = -1; i <= 1; i += 2)
            {
                Lotus(new Vector2(x * .81f, 5.46f * i), 1.91f, 8, c);
                m.Box(x, .013f, z * i, .68f, .003f, .68f, c.Accent, Pi4);
                m.Box(x, .016f, z * i, .35f, .003f, .35f, c.Line, Pi4);
            }
        }
        // Offerings scattered along both wings, clear of the central emblem.
        for (int i = 0; i < 145; i++)
        {
            var p = f.Limit(new Vector2(F(-13.33f, 13.33f), F(-9.49f, 9.49f)));
            if (p.LengthSquared() < 49) continue;
            float angle = F(-PI, PI);
            float h = .025f + i * .00002f;
            m.Box(p.X, h, p.Y, .192f, .001f, .316f, i % 2 == 0 ? 0xffde8a : 0xcfa668, angle, .81f);
            m.Box(p.X, h + .002f, p.Y, .08f, .001f, .081f, 0x835038, angle);
        }
    }

    void Spectator(Vector2 pos, float height, Vector2 facing, int seat)
    {
        const int mask = 0xcbad96;
        Vector2 u = facing.Orthogonal();
        int cloth = seat % 3 == 0 ? 0x64304b : 0x36263f;
        m.Tube(pos.X, height, pos.Y, .51f, .32f, .96f, cloth, 7);
        m.Gem(pos.X, height + 1.09f, pos.Y, .33f, .42f, 1, 0x241b32);
        Vector2 face = pos + facing * .21f;
        m.Gem(face.X, height + 1.13f, face.Y, .285f, .352f, 1, mask);
        foreach (int sign in new[] { -1, 1 })
        {
            Vector2 eye = face + facing * .242f + u * (.109f * sign);
            m.Gem(eye.X, height + 1.18f, eye.Y, .056f, .063f, 1, 0x4b2332);
            var horn = pos + u * (.24f * sign);
            m.Rod(W(horn, height + 1.31f), W(horn + u * (.15f * sign), height + 1.65f), .084f, .002f, mask, 5);
        }
    }

    void OperaHouse(Battlefield f)
    {
        float back = -f.Z - .89f;
        m.Box(0, 1.46f, back - 1.12f, 27, 4.22f, .65f, 0x361430);
        m.Box(0, -.24f, back - .29f, 29, .37f, 2.24f, 0x70293b);
        for (int i = -3; i <= 3; i++) Spectator(new(i * 1.27f, back - .04f), .05f, Vector2.Down, i);
        foreach (int s in new[] { -1, 1 })
        {
            m.Box(s * (f.X + 2.67f), .15f, 0, 3.72f, .51f, 21, 0x67303c);
            for (int j = -6; j <= 6; j++)
                for (int row = 0; row < 2; row++)
                {
                    var p = new Vector2(s * (f.X + 1.44f + 1.49f * row), j * 1.54f + row * .57f);
                    if (row == 1) m.Box(p.X, .65f, p.Y, 1.44f, .51f, 1.5f, 0x4b2534);
                    Spectator(p, .38f + row * .52f, Vector2.Left * s, j + row);
                }
            // Drop the curtain in folds and tie it back in gold.
            for (int j = 0; j < 27; j++)
            {
                float x = s * (4.65f + j * .34f);
                var a = new Vector3(x - 2.3f * s, 4.6f, back);
                var knot = new Vector3(x + 1.1f * s, 1.65f, back + .15f * Cos(j));
                var b = new Vector3(x, .035f, back + .2f * Sin(j * 1.6f));
                int fabric = j % 3 == 0 ? 0xc92d3b : 0x941731;
                m.Rod(a, knot, .39f, .27f, fabric, 6);
                m.Rod(knot, b, .27f, .45f, fabric, 6);
                m.Rod(knot, knot + Vector3.Up * .13f, .32f, .32f, Gold, 6);
                m.Rod(b, b + Vector3.Up * .086f, .45f, .45f, Gold, 6);
            }
            float edge = s * (f.X + .81f);
            Fence(new(edge, -7.7f), new(edge, 7.7f), false, false);
            for (int i = -1; i <= 1; i++)
            {
                m.Tube(edge, 0, 6.4f * i, .28f, .22f, 3, Red, 8);
                Lamp(edge, 2.83f, 6.4f * i, 1.55f);
            }
            Fence(new(s * 2.3f, f.Z + 1.64f), new(s * 10.45f, f.Z + 1.64f), false, false);
        }
        Deck(new(0, f.Z), Vector2.Down, 2.33f, 0x763f3a);
        Seal(new(0, f.Z + 1.25f), Vector2.Right, 2.33f);
    }
}

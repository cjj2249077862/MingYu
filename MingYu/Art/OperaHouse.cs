using Godot;
using static System.MathF;
using static Figure;

internal sealed partial class Arena
{
    void PaintedStage(Battlefield f, Palette c)
    {
        m.Medallion(new(0, .008f, 0), 6.68f, true, 0xfad8de);
        m.Band(0, .011f, 0, 6.61f, .074f, 0x96532b, 72);
        foreach (int sign in new[] { -1, 1 })
        {
            float z = sign * 7.15f, x = sign * 10.56f;
            m.Box(x, .008f, 0, .45f, .003f, 15, c.Line);
            m.Box(x, .011f, 0, .052f, .002f, 15, c.Accent);
            m.Box(0, .008f, z, 21.12f, .003f, .45f, c.Line);
            m.Box(0, .011f, z, 21.12f, .002f, .065f, c.Accent);
            for (int i = -1; i <= 1; i += 2)
            {
                m.Medallion(new(x * .81f, .009f, 5.46f * i), 1.92f, true, 0xfde2c6);
                m.Box(x, .013f, z * i, .68f, .003f, .68f, c.Accent, Pi4);
                m.Box(x, .016f, z * i, .35f, .003f, .35f, c.Line, Pi4);
            }
        }
        // Offerings scattered along both wings, clear of the central emblem.
        for (int i = 0; i < 76; i++)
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
        Vector2 u = facing.Orthogonal();
        int cloth = seat % 3 == 0 ? 0x64304b : 0x36263f;
        float shoulder = height + .824f + .09f * Cos(seat * 7.32f);
        m.Loft(cloth, 10, new(height, .51f, .45f, pos.X, pos.Y), new(shoulder - .33f, .352f, .346f, pos.X, pos.Y),
            new(shoulder, .42f, .39f, pos.X, pos.Y), new(shoulder + .15f, .214f, .211f, pos.X, pos.Y));
        m.Oval(W(pos, shoulder + .342f), .31f, .385f, .321f, 0x241b32);
        m.Tube(pos.X, shoulder + .538f, pos.Y, .334f, .271f, .164f, 0x48263b, 9);
        m.Tube(pos.X, shoulder + .593f, pos.Y, .328f, .322f, .032f, 0x976830, 9);
        Vector2 face = pos + facing * .28f;
        FaceCurve(face.X, shoulder + .374f, face.Y, .242f, .312f, (seat + 8) % 6, facing, .72f);
        foreach (int sign in Sides)
        {
            var sleeve = pos + u * .338f * sign;
            m.Rod(W(sleeve, shoulder), W(sleeve + facing * .318f, shoulder - .368f), .152f, .207f, cloth, 8);
            m.Trim(W(sleeve + facing * .162f, shoulder + .092f), W(pos + facing * .391f, shoulder - .147f),
                W(pos - u * sign * .279f + facing * .276f, shoulder - .295f), .032f, 0x935031);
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
            StageCurtain(back, s);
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

    void StageCurtain(float back, int s)
    {
        // The folds gather into a gold tie at two thirds of the drop.
        Vector3 Fold(float t, float v)
        {
            float gather = 1 - Mathf.SmoothStep(.013f, .39f, Abs(v - .643f));
            float wave = Sin(18 * PI * t + .57f * v);
            return new(s * (Mathf.Lerp(2.06f, 4.33f, v) + t * (12.03f - v * 2.31f) + gather * (1.92f - 2.77f * t)),
                4.93f - v * (4.91f - .121f * wave), back + .28f + (.28f - .119f * gather) * wave + .221f * v);
        }
        for (int j = 0; j < 54; j++)
        {
            float a = j / 54f, b = (j + 1) / 54f;
            for (int i = 0; i < 9; i++)
            {
                float v = i / 9f, w = (i + 1) / 9f;
                m.Panel(Fold(a, v), Fold(b, v), Fold(b, w), Fold(a, w),
                    new(2.507f + a * .482f, .506f + v * .481f, .482f / 54, .481f / 9),
                    .923f + .24f * Sin(18 * PI * a));
            }
            m.Rod(Fold(a, .644f), Fold(b, .644f), .068f, .074f, Gold, 6);
            m.Rod(Fold(a, 1), Fold(b, 1), .042f, .042f, Gold, 6);
        }
        var knot = Fold(.024f, .645f) + new Vector3(0, 0, .36f);
        m.Gem(knot.X, knot.Y, knot.Z, .157f, .287f, 1, 0xffda61);
        m.Rod(knot, knot - Vector3.Up * .921f, .032f, .119f, Gold, 8);
        foreach (float x in new[] { 4.85f, 10.85f })
        {
            m.Rod(new(s * x, 4.621f, back + .867f), new(s * x, 2.963f, back + .867f), .035f, .028f, Gold);
            PaperLight(s * x, 2.41f, back + .867f, 1.134f);
        }
    }
}

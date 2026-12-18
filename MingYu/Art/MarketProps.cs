using Godot;
using static System.MathF;

internal sealed partial class Arena
{
    void LanternCord(float x, float z, float w, float h, int count)
    {
        Vector3 Tie(float u) => new(x + u * w * .5f, h + .49f * u * u, z);
        for (int i = 0; i < count; i++)
        {
            float u = i * 2f / count - 1;
            var p = Tie(u + 1f / count);
            m.Rod(Tie(u), Tie(u + 2f / count), .027f, .027f, 0x492936, 5);
            m.Rod(p, p - Vector3.Up * .46f, .017f, .016f, 0xae622c, 5);
            PaperLight(p.X, p.Y - .58f, p.Z, .79f);
        }
    }

    void PaperLight(float x, float y, float z, float r)
    {
        void Layer(float bottom, float top, float low, float high, int color)
        {
            m.Tube(x, y + bottom * r, z, low * r, high * r, (top - bottom) * r, color, 12);
        }
        if (y > 1.04f * r) m.Hook = y + .62f * r;
        m.Finish = Shapes.Surface.Lantern;
        m.Loft(0xff5922, 16, new(y - .48f * r, .183f * r, .183f * r, x, z), new(y - .384f * r, .306f * r, .306f * r, x, z),
            new(y - .209f * r, .373f * r, .373f * r, x, z), new(y, .392f * r, .392f * r, x, z),
            new(y + .21f * r, .366f * r, .366f * r, x, z), new(y + .368f * r, .302f * r, .302f * r, x, z), new(y + .46f * r, .178f * r, .178f * r, x, z));
        m.Finish = Shapes.Surface.Solid;
        var center = new Vector3(x, y, z);
        for (int i = 0; i < 10; i++)
        {
            var v = new Vector3(Cos(i * Tau / 10), 0, Sin(i * Tau / 10)) * r;
            var a = center + v * .397f;
            var up = Vector3.Up * r;
            m.Trim(a, center + v * .372f + up * .21f, center + v * .318f + up * .38f, .014f * r, 0xe43715);
            m.Trim(a, center + v * .381f - up * .203f, center + v * .316f - up * .393f, .014f * r, 0xb42f17);
        }
        m.Finish = Shapes.Surface.Brass;
        Layer(-.535f, -.449f, .219f, .219f, 0x793322);
        Layer(.435f, .51f, .201f, .178f, 0x952810);
        Layer(.51f, .536f, .174f, .166f, Gold);
        Layer(.535f, .619f, .116f, .055f, 0x893327);
        m.Finish = Shapes.Surface.Solid;
        if (y > 1.04f * r)
        {
            Layer(-.93f, -.534f, .068f, .025f, 0xf0381d);
            Layer(-.67f, -.59f, .057f, .067f, Gold);
        }
        else
        {
            Layer(-.608f, -.53f, .289f, .247f, 0x703624);
            Layer(-.531f, -.495f, .232f, .216f, Gold);
        }
        m.Hook = 0;
        Lights.Add(center);
    }

    void TeaTable(float x, float z)
    {
        Shade(x, z, 1.69f, 1.25f);
        foreach (int s in Sides) foreach (int t in Sides)
        {
            m.Tube(x + s * .783f, 0, z + .415f * t, .064f, .079f, .86f, 0x5c332b, 6);
            m.Tube(x + s * .783f, .038f, z + .415f * t, .069f, .083f, .144f, 0xb67435, 6);
        }
        m.Box(x, .84f, z, 1.94f, .16f, 1.12f, 0x944934);
        m.Finish = Shapes.Surface.Plank;
        for (int k = -1; k <= 1; k++)
            m.Box(x, .932f, z + .343f * k, 1.84f, .032f, .334f, k == 0 ? 0xb46c39 : 0x9c542e);
        m.Finish = Shapes.Surface.Solid;
        for (int side = -1; side <= 1; side += 2)
            m.Box(x, .616f, z + .404f * side, 1.63f, .133f, .084f, 0x683723);
        foreach (int side in Sides)
        {
            float u = x + side * 1.39f;
            Shade(u, z, .62f, .86f);
            m.Tube(u, .56f, z, .321f, .338f, .11f, 0x88412a, 14);
            m.Tube(u, .671f, z, .347f, .348f, .042f, 0xba7237, 14);
            m.Tube(u, .714f, z, .302f, .306f, .015f, 0x95522b, 14);
            for (int j = 0; j < 3; j++)
            {
                var v = new Vector3(Cos(j * Tau / 3), 0, Sin(j * Tau / 3));
                m.Rod(new Vector3(u, 0, z) + v * .278f, new Vector3(u, .6f, z) + v * .204f, .051f, .053f, Wood, 5);
            }
            m.Finish = Shapes.Surface.Porcelain;
            m.Tube(x + side * .56f, .95f, z + .23f, .132f, .165f, .046f, 0xf1d9ba);
            m.Tube(x + side * .56f, .99f, z + .23f, .063f, .1f, .121f, 0xf0e4bd);
            m.Tube(x + side * .56f, 1.11f, z + .23f, .078f, .077f, .004f, 0x734732);
            m.Finish = Shapes.Surface.Solid;
        }
        m.Finish = Shapes.Surface.Brass;
        m.Oval(new(x, 1.162f, z - .13f), .263f, .215f, .246f, 0xba6b28, 14);
        m.Oval(new(x, 1.464f, z - .13f), .049f, .052f, .049f, 0xf4b457, 8);
        for (int j = 0; j < 9; j++)
        {
            Vector3 Arc(int n)
            {
                float a = -1.76f + n * .369f;
                return new(x + .23f + .157f * Cos(a), 1.193f + .159f * Sin(a), z - .131f);
            }
            m.Rod(Arc(j), Arc(j + 1), .023f, .025f, Gold, 6);
        }
        Steam.Add(new(x - .392f, 1.389f, z - .081f));
        m.Tube(x, 1.36f, z - .13f, .154f, .12f, .061f, 0xd28a45);
        m.Rod(new(x - .142f, 1.12f, z - .08f), new(x - .395f, 1.37f, z - .08f), .096f, .047f, 0xdb8747);
        m.Finish = Shapes.Surface.Solid;
    }

    void PlumVase(float x, float z)
    {
        m.Finish = Shapes.Surface.Porcelain;
        Shade(x, z, .66f, .88f);
        m.Tube(x, 0, z, .244f, .37f, .415f, 0x7197ac, 12);
        m.Tube(x, .415f, z, .37f, .334f, .26f, 0xdee7e2, 12);
        m.Tube(x, .675f, z, .334f, .194f, .149f, 0x9abdd1, 12);
        m.Tube(x, .819f, z, .195f, .24f, .142f, 0x294c78);
        m.Tube(x, .958f, z, .249f, .261f, .051f, 0xcad9d8);
        for (int j = 0; j < 9; j++)
        {
            float a = j * Tau / 9;
            m.Gem(x + .34f * Cos(a), .536f, z + .34f * Sin(a), .061f, .122f, 1, 0x244e7e, 5);
        }
        m.Finish = Shapes.Surface.Solid;
        for (int i = 0; i < 6; i++)
        {
            var a = new Vector3(x, .92f, z);
            var b = new Vector3(x + F(-.97f, .54f), F(1.94f, 2.86f), z + F(-.34f, .36f));
            var mid = a.Lerp(b, .61f) + Vector3.Right * F(-.17f, .17f);
            m.Rod(a, mid, .038f, .022f, 0x492126, 5);
            m.Rod(mid, b, .025f, .007f, 0x452526, 5);
            for (int j = 0; j < 8; j++)
            {
                var v = mid.Lerp(b, F(-.18f, 1.01f)) + new Vector3(F(-.134f, .134f), F(-.06f, .06f), F(-.065f, .065f));
                m.Gem(v.X, v.Y, v.Z, F(.042f, .115f), .068f, 1, j % 2 == 0 ? 0xf25452 : 0xcb202b, 5);
            }
        }
    }

    void Cart(float x, float z)
    {
        Shade(x, z, 1.3f, 1.21f);
        m.Finish = Shapes.Surface.Plank;
        for (int j = 0; j < 4; j++) m.Box(x, .128f + .22f * j, z, 1.31f, .209f, .94f, 0x693930);
        m.Finish = Shapes.Surface.Solid;
        m.Box(x, .876f, z, 1.37f, .156f, 1, 0x854733);
        foreach (int s in Sides)
        {
            m.Box(x + s * .52f, .472f, z, .078f, .985f, 1.016f, 0xb07034);
            m.Box(x, .046f, z + s * .43f, 1.41f, .107f, .133f, 0x382536);
        }
        m.Finish = Shapes.Surface.Brass;
        m.Box(x, .674f, z + .497f, .214f, .29f, .062f, Gold);
        m.Gem(x, .682f, z + .548f, .064f, .07f, 1, 0x432225, 8);
        for (int j = 0; j < 12; j++)
        {
            Vector3 Hoop(int n) => new(x + .113f * Cos(n * Tau / 12), .474f + .13f * Sin(n * Tau / 12), z + .559f);
            m.Rod(Hoop(j), Hoop(j + 1), .025f, .026f, Gold, 6);
        }
        m.Finish = Shapes.Surface.Solid;
        for (int i = 0; i < 3; i++) m.Rod(new(x - .48f, .99f, z + (i - 1) * .143f), new(x + .28f, 1.075f, z + (i - 1) * .143f), .081f, .09f, 0xf1c589, 7);
    }
}

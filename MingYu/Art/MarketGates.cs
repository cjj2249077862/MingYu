using Godot;
using static System.MathF;

// Distinct landmarks on the back bank. The playable outline and telegraphed
// spawn gates stay put, even where the facade continues behind them.
internal sealed partial class Arena
{
    void LockedGate(Battlefield field)
    {
        float z = -field.Z - 1.87f;
        m.Finish = Shapes.Surface.Carving;
        m.Box(0, -.22f, z - 1.49f, 21.71f, .49f, 6.44f, 0x55404c);
        for (int j = 0; j < 3; j++)
        {
            m.Box(0, .096f + j * .135f, z + 1.31f - .35f * j, 8.44f - .41f * j, .154f, .403f, 0x82626a);
            m.Box(0, .184f + j * .135f, z + 1.45f - .35f * j, 8.47f - .41f * j, .028f, .058f, 0xc79057);
        }
        m.Finish = Shapes.Surface.Solid;
        m.Box(0, 2.61f, z - 1.22f, 8.802f, 5.28f, 2.42f, 0x431728);
        m.Panel(new(-4.26f, 5.235f, z), new(4.26f, 5.235f, z),
            new(4.26f, .438f, z + .333f), new(-4.26f, .438f, z + .333f),
            new(.504f, .503f, .49f, .488f), .94f);
        foreach (int s in Sides)
        {
            float x = s * 4.24f;
            LacquerPost(x, z + .431f, 5.47f);
            m.Box(x, 4.91f, z + .65f, .447f, .421f, 1.27f, Wood);
            m.Box(x, 4.72f, z + .718f, .357f, .146f, 1.01f, Gold);
            m.Rod(new(x, 4.81f, z + 1.05f), new(s * 3.63f, 3.32f, z + 1.03f), .046f, .038f, Gold, 6);
            PaperLight(s * 3.63f, 2.956f, z + 1.03f, 1.23f);
            m.Box(7.665f * s, 1.836f, z - 1.12f, 6.51f, 3.91f, 2.33f, 0x442433);
            m.Panel(new(7.665f * s - 3.19f, 3.66f, z + .074f), new(7.665f * s + 3.19f, 3.66f, z + .074f),
                new(7.665f * s + 3.19f, .182f, z + .361f), new(7.665f * s - 3.19f, .182f, z + .361f),
                new(.507f, .006f, .478f, .49f), .68f);
            StreetTileRoof(7.665f * s, z - 1.063f, 3.74f, 6.54f, 3.93f, false);
            Banner(7.42f * s, z + .708f);
            LacquerPost(10.24f * s, z + .261f, 3.69f);
            // Two heavy chains converging at the seal.
            var a = new Vector3(s * 3.14f, 3.82f, z + .393f);
            var b = new Vector3(0, 1.621f, z + .626f);
            for (int i = 0; i < 14; i++)
            {
                float t = i / 14f;
                var p = a.Lerp(b, t) - new Vector3(0, .48f * Sin(PI * t), 0);
                var q = a.Lerp(b, t + 1 / 14f) - new Vector3(0, .48f * Sin(PI * (t + 1 / 14f)), 0);
                var v = new Vector3(.049f * s, -.078f, 0);
                m.Rod(p, q, .074f, .07f, 0x382637, 7);
                if (i % 2 == 0) m.Rod(p + v, q + v, .039f, .042f, 0xb08348, 6);
            }
        }
        StreetTileRoof(0, z - 1.28f, 5.35f, 9.81f, 4.31f, false);
        m.Box(0, 1.677f, z + .761f, .929f, 1.16f, .214f, 0xa7722d);
        m.Box(0, 1.676f, z + .886f, .798f, 1.02f, .064f, 0xac2718);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Trim(new(0, 2.09f, z + .937f), new(.33f * s, 1.67f, z + .937f), new(0, 1.26f, z + .937f), .041f, Gold);
            m.Trim(new(0, 1.95f, z + .956f), new(.153f * s, 1.67f, z + .956f), new(0, 1.376f, z + .956f), .028f, 0xffde80);
        }
        m.Gem(0, 1.67f, z + 1.011f, .112f, .161f, 1, 0xffd157);
    }

    void LionBridge(Battlefield f)
    {
        const float HalfSpan = 4.05f;
        float cordZ = -f.Z - 4.86f;
        foreach (int s in Sides)
        {
            float z = -f.Z - 1.87f;
            m.Finish = Shapes.Surface.Carving;
            m.Box(s * 6.21f, -.216f, z - .506f, 4.22f, .496f, 3.84f, 0x5b606c);
            m.Finish = Shapes.Surface.Solid;
            GuardianLion(s * 6.11f, z, s);
            LacquerPost(s * HalfSpan, cordZ, 3.68f);
            m.Tube(s * HalfSpan, 3.46f, cordZ, .299f, .299f, .14f, Gold, 10);
            Banner(s * 8.33f, z - .22f);
            PaperLight(s * 7.38f, .61f, z + .621f, .987f);
            for (int k = 0; k < 3; k++)
                PaperLight((10.17f + k * 1.51f) * s, .44f, z + .87f, .73f);
        }
        LanternCord(0, cordZ, 2 * HalfSpan, 3.03f, 8);
    }

    void GuardianLion(float x, float z, int side)
    {
        const int Stone = 0x808798, Deep = 0x48536a, Light = 0xc0b6a8;
        m.Finish = Shapes.Surface.Carving;
        m.Box(x, .168f, z, 2.75f, .357f, 2.41f, Deep);
        m.Box(x, .481f, z, 2.55f, .36f, 2.24f, Stone);
        m.Box(x, .724f, z, 2.708f, .178f, 2.374f, Light);
        m.Loft(Stone, 12, new(.77f, .972f, .791f, x, z - .284f), new(1.452f, .806f, .886f, x, z - .064f),
            new(2.083f, .734f, .594f, x, z + .062f), new(2.593f, .691f, .495f, x, z + .009f));
        for (int s = -1; s <= 1; s += 2)
        {
            m.Oval(new(x + .7f * s, 1.239f, z - .366f), .411f, .568f, .505f, Deep, 10);
            m.Rod(new(x + .46f * s, .877f, z + .702f), new(x + .625f * s, 2.086f, z + .197f), .263f, .346f, Stone, 10);
            m.Oval(new(x + .502f * s, .97f, z + .751f), .415f, .206f, .312f, Stone);
            for (int j = -1; j <= 1; j++)
                m.Oval(new(x + .5f * s + .204f * j, .934f, z + .988f), .115f, .124f, .143f, Light, 7);
            m.Trim(new(x + s * .846f, 2.346f, z + .161f), new(x + s * .456f, 1.92f, z + .684f),
                new(x, 1.756f, z + .774f), .092f, 0x9e462b);
        }
        m.Gem(x, 1.629f, z + .806f, .165f, .212f, 1, Gold, 9);
        float midX = x - .098f * side;
        m.Oval(new(midX, 2.721f, z + .231f), .927f, .888f, .83f, Stone, 14);
        for (int j = 0; j < 15; j++)
        {
            float a = j * Tau / 15;
            float u = midX + .862f * Cos(a), y = 2.702f + .837f * Sin(a);
            m.Oval(new(u, y, z + .278f), .256f, .243f, .344f, Deep, 9);
            m.Oval(new(u, y + .04f, z + .494f), .167f, .193f, .187f, Stone, 8);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            m.Oval(new(midX + s * .352f, 2.848f, z + .926f), .217f, .177f, .135f, Deep, 9);
            m.Oval(new(midX + s * .32f, 2.876f, z + 1.026f), .109f, .091f, .075f, 0xf5b451, 8);
            m.Trim(new(midX + .055f * s, 2.895f, z + 1.043f), new(midX + .334f * s, 3.098f, z + .966f),
                new(midX + .81f * s, 3.211f, z + .569f), .132f, Light);
            m.Oval(new(midX + .276f * s, 2.534f, z + .968f), .311f, .251f, .239f, Light, 9);
            m.Tube(midX + .299f * s, 2.091f, z + 1.009f, .027f, .079f, .31f, 0xedcda1, 7);
        }
        m.Oval(new(midX, 2.682f, z + 1.151f), .268f, .153f, .136f, 0x414354, 10);
        m.Oval(new(midX, 2.121f, z + .896f), .489f, .133f, .283f, Stone, 10);
        m.Finish = Shapes.Surface.Solid;
    }
}

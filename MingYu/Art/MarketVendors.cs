using Godot;
using static System.MathF;

// The proprietor stays behind the counter. Mask faces are wrapped around
// narrow curved panels so their edges are not rectangular from above.
internal sealed partial class Arena
{
    void MaskSeller(float x, float z)
    {
        const int cloth = 0x452728;
        m.Box(x, 1.974f, z - .128f, 2.04f, 1.904f, .12f, 0x2b1b1d);
        m.Loft(cloth, 14, new(1.055f, .479f, .31f, x, z), new(1.43f, .525f, .279f, x, z),
            new(1.762f, .561f, .293f, x, z), new(1.921f, .289f, .202f, x, z));
        m.Oval(new(x, 2.123f, z), .32f, .383f, .286f, 0x251822, 12);
        m.Oval(new(x, 2.361f, z - .042f), .299f, .18f, .241f, 0x452225);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Trim(new(x + .33f * s, 1.799f, z + .197f), new(x, 1.488f, z + .314f),
                new(x - .213f * s, 1.232f, z + .292f), .058f, 0x99532d);
            var elbow = new Vector3(x + .617f * s, 1.335f, z + .199f);
            m.Rod(new(x + .38f * s, 1.677f, z), elbow, .207f, .181f, 0x68362a, 9);
            m.Rod(elbow, new(x + .348f * s, 1.316f, z + .392f), .185f, .155f, cloth, 9);
            m.Rod(new(x + .426f * s, 1.314f, z + .347f), new(x + .393f * s, 1.306f, z + .383f), .156f, .153f, 0xc17f38, 8);
            m.Oval(new(x + .264f * s, 1.299f, z + .456f), .149f, .076f, .096f, 0xe0a06a);
            m.Trim(new(x + .183f * s, 2.201f, z + .152f), new(x + .281f * s, 2.354f, z + .026f),
                new(x + .333f * s, 2.613f, z - .128f), .072f, Gold);
        }
        FaceCurve(x, 2.074f, z + .282f, .303f, .362f, 2);
        m.Tube(x, 1.224f, z + .463f, .164f, .164f, .054f, Gold, 10);
    }

    void MaskStand(float x, float z, int index)
    {
        m.Tube(x, 1.192f, z, .067f, .046f, .228f, 0x55221a, 7);
        m.Tube(x, 1.196f, z, .229f, .208f, .07f, 0x562728, 9, .66f);
        m.Oval(new(x, 1.55f, z - .075f), .233f, .303f, .116f, 0x6c3623);
        FaceCurve(x, 1.57f, z + .038f, .251f, .323f, index);
    }

    void FaceCurve(float x, float y, float z, float w, float h, int index,
        Vector2 facing = default, float tint = 1.07f)
    {
        if (facing == Vector2.Zero) facing = Vector2.Down;
        var right = facing.Orthogonal();
        float u = (123 + 110 * index) / 1586f;
        Vector3 Corner(float a, float b)
        {
            float width = 1 - .25f * b * b - .08f * b;
            var ground = new Vector2(x, z) + right * (w * a * width) + facing * (w * .56f * (1 - a * a) + b * h * .193f);
            return new(ground.X, y - h * b, ground.Y);
        }
        for (int j = 0; j < 3; j++)
            for (int k = 0; k < 4; k++)
            {
                float a = .5f * k - 1, b = j * 2f / 3 - 1;
                float c = a + .5f, d = b + 2f / 3;
                m.Panel(Corner(a, b), Corner(c, b), Corner(c, d), Corner(a, d),
                    new(u + .0248f * a, .165f + .0554f * b, .0124f, .03693f), tint);
            }
    }

    void Dumplings(float x, float z)
    {
        Shade(x, z, 1.26f, 1.07f);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int t = -1; t <= 1; t += 2) m.Box(x + .38f * s, .393f, z + .36f * t, .094f, .79f, .094f, Wood);
            m.Box(x, .276f, z + .36f * s, .8f, .128f, .064f, Wood);
        }
        m.Box(x, .77f, z, 1.07f, .114f, 1.035f, Wood);
        m.Box(x, .84f, z, 1.027f, .034f, 1, 0xb46d39);
        for (int i = 0; i < 3; i++)
        {
            float h = .85f + i * .203f;
            m.Tube(x, h, z, .417f, .412f, .212f, 0xd98944, 16);
            m.Tube(x, h, z, .428f, .431f, .041f, 0x90502e, 16);
            m.Tube(x, h + .182f, z, .423f, .429f, .027f, 0xf1b763, 16);
        }
        m.Tube(x, 1.469f, z, .366f, .376f, .009f, 0x82492a, 16);
        for (int j = 0; j < 5; j++)
        {
            float a = j * Tau / 5;
            var at = new Vector3(x + .218f * Cos(a), 1.493f, z + .218f * Sin(a));
            m.Oval(at, .114f, .088f, .119f, 0xf4d59a, 9);
            m.Gem(at.X, at.Y + .086f, at.Z, .036f, .047f, 1, 0xffe7b1, 7);
        }
        Steam.Add(new(x, 1.58f, z));
    }
}

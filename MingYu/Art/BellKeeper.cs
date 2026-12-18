using Godot;
using static System.MathF;

// The shoulders, V-shaped collar and two embroidered back panels are the
// most visible details from the raised camera. +X is the wearer's front.
static class BellKeeper
{
    const int Silk = 0x282634, Fold = 0x403543, Shadow = 0x191827, Edge = 0xd49340;
    const int Red = 0xe12719, Light = 0xff4930, Skin = 0xe4a073, Hair = 0x191322;

    public static void Jacket(Shapes m)
    {
        m.Loft(Silk, 16, new(.686f, .262f, .317f), new(.963f, .202f, .231f),
            new(1.09f, .232f, .273f), new(1.29f, .237f, .383f, .012f),
            new(1.402f, .189f, .391f), new(1.473f, .165f, .155f));
        m.Tube(0, 1.38f, 0, .136f, .158f, .286f, Skin, 12, .99f);
        foreach (int s in new[] { -1, 1 })
        {
            // Crossed lapels and edging on the back of the vest.
            var a = new Vector3(-.131f, 1.431f, s * .296f);
            var b = new Vector3(-.244f, 1.254f, s * .111f);
            var c = new Vector3(-.211f, 1.148f, 0);
            m.Trim(a, b, c, .036f, Fold);
            m.Trim(a + Vector3.Up * .014f, b - Vector3.Right * .027f, c, .014f, Edge);
            m.Trim(new(.15f, 1.398f, s * .229f), new(.262f, 1.238f, s * .035f), new(.191f, 1.007f, -.143f * s),
                .042f, 0x675042);
            m.Trim(new(.209f, 1.379f, s * .21f), new(.296f, 1.238f, s * .045f), new(.231f, 1.041f, -.129f * s),
                .014f, Edge);
            m.Trim(new(-.187f, 1.317f, s * .16f), new(-.223f, 1.187f, s * .155f), new(-.122f, 1.023f, s * .187f),
                .028f, 0x363341);
        }

        Coat(m);
        m.Loft(0x932424, 14, new(.884f, .273f, .303f), new(.942f, .284f, .319f),
            new(.979f, .267f, .317f), new(1.048f, .253f, .288f));
        m.Tube(0, .942f, 0, .277f, .257f, .056f, Red, 14, 1.18f);
        m.Finish = Shapes.Surface.Brass;
        m.Box(.271f, .972f, 0, .076f, .107f, .176f, Edge);
        m.Box(-.264f, .963f, 0, .058f, .106f, .141f, 0x9b5d29);
        m.Gem(-.309f, .974f, 0, .053f, .073f, 1, 0xffdd88, 5);
        m.Finish = Shapes.Surface.Silk;
        m.Loft(0xc51b14, 16, new(1.337f, .252f, .297f), new(1.431f, .309f, .353f, -.035f),
            new(1.496f, .269f, .341f, -.047f), new(1.533f, .171f, .204f));
        m.Tube(-.026f, 1.453f, 0, .316f, .265f, .052f, Light, 16, 1.12f);
        m.Oval(new(-.296f, 1.46f, 0), .114f, .112f, .127f, 0xad1610, 9);
    }

    static void Coat(Shapes m)
    {
        // Overlapping tails are open in front so the leg motion reads through.
        m.Finish = Shapes.Surface.Silk;
        for (int i = -3; i <= 3; i++)
        {
            float mid = i * .574f;
            float offset = Cos(mid);
            Vector3 Point(float theta, float t)
            {
                float a = mid + theta * (.32f + .032f * t);
                float swing = t * t;
                return new(-Cos(a) * (.26f + .245f * t) - swing * .28f, .932f - t * (.533f + .083f * offset) + .042f * t * theta,
                    Sin(a) * (.278f + .221f * t) + Sin(mid) * .099f * swing);
            }
            for (int j = 0; j < 3; j++)
            {
                float t = j / 3f, next = (j + 1) / 3f;
                foreach (int s in new[] { -1, 1 })
                {
                    m.Quad(Point(0, t), Point(s, t), Point(s, next), Point(0, next),
                        i % 2 == 0 ? Silk : Shadow, s == 1 ? 1.23f : 1f);
                    m.Rod(Point(s, t), Point(s, next), .011f, .012f, i % 2 == 0 ? 0xaa703f : Fold, 4);
                }
            }
            m.Quad(Point(-1, .925f), Point(1, .925f), Point(1, 1), Point(-1, 1), Edge);
            if ((i & 1) == 0)
            {
                foreach (int s in new[] { -1, 1 })
                    m.Trim(Point(0, .5f), Point(s * .56f, .718f), Point(0, .88f), .019f, Edge);
                var knot = Point(0, .72f);
                m.Gem(knot.X, knot.Y, knot.Z, .032f, .047f, 1, 0xf3b450, 5);
            }
        }
        m.Finish = Shapes.Surface.Solid;
    }

    public static void Head(Shapes m)
    {
        m.Loft(Skin, 14, new(-.184f, .093f, .073f, .113f), new(-.127f, .171f, .138f, .067f),
            new(.028f, .215f, .181f, .032f), new(.179f, .2f, .182f, .01f), new(.255f, .148f, .138f));
        m.Trim(new(.242f, .066f, 0), new(.265f, -.026f, 0), new(.226f, -.047f, 0), .032f, 0xd4895c);
        m.Trim(new(.222f, -.092f, -.058f), new(.234f, -.097f, 0), new(.222f, -.092f, .058f), .011f, 0x74352b);
        foreach (int s in new[] { -1, 1 })
        {
            m.Oval(new(.017f, -.006f, .177f * s), .042f, .067f, .033f, Skin, 7);
            m.Trim(new(.24f, .036f, .024f * s), new(.234f, .066f, s * .081f), new(.189f, .073f, .142f * s), .022f, Hair);
            m.Trim(new(.248f, .016f, s * .037f), new(.24f, .008f, s * .072f), new(.201f, .027f, .131f * s), .016f, 0x301d26);
        }
        m.Loft(Hair, 16, new(-.166f, .115f, .124f, -.114f), new(-.043f, .159f, .186f, -.097f),
            new(.1f, .233f, .207f, -.035f), new(.174f, .253f, .209f, -.021f),
            new(.278f, .193f, .157f, -.056f), new(.351f, .097f, .085f, -.101f));
        for (int j = -3; j <= 3; j++)
        {
            float v = j * .057f;
            m.Trim(new(.217f - .018f * Abs(j), .133f, v), new(.044f, .304f - .009f * j * j, v * .94f),
                new(-.137f, .35f, v * .44f), .038f, j % 2 == 0 ? 0x2b2436 : 0x211a2c);
        }
        foreach (int s in new[] { -1, 1 })
        {
            m.Trim(new(.188f, .186f, .133f * s), new(.131f, .086f, s * .193f), new(.136f, -.104f, .177f * s), .041f, Hair);
            m.Trim(new(-.079f, .304f, .107f * s), new(-.239f, .147f, s * .113f), new(-.247f, -.101f, .117f * s), .055f, 0x231d2b);
            m.Trim(new(.092f, .232f, .189f * s), new(-.071f, .118f, s * .203f), new(-.213f, .019f, .167f * s), .033f, Hair);
        }
        m.Tube(-.091f, .293f, 0, .099f, .106f, .077f, 0x9e291c, 10);
        m.Tube(-.091f, .331f, 0, .109f, .109f, .031f, Edge);
        m.Oval(new(-.109f, .433f, 0), .139f, .108f, .114f, Hair, 11);
        m.Trim(new(-.23f, .429f, 0), new(-.131f, .531f, 0), new(.022f, .444f, 0), .019f, 0x392e3c);
        m.Rod(new(-.147f, .384f, -.191f), new(-.064f, .418f, .176f), .018f, .028f, Edge, 7);
    }
}

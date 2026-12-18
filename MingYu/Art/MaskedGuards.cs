using Godot;
using static System.MathF;

static class MaskedGuards
{
    const int Ink = 0x211d2d, Leather = 0x563132, Ribbon = 0xb1291d;
    const int Bone = 0xffe4b6, Vermilion = 0xd4321e;

    public static void Uniform(Shapes m, Role role, int robe, bool armor)
    {
        int trim = role is Role.King or Role.Elite ? 0xe9a242 : 0xc28d55;
        m.Loft(robe, 12, new(.68f, .296f, .36f), new(.92f, .231f, .281f),
            new(1.18f, .248f, .329f), new(1.38f, .276f, .414f, -.056f), new(1.477f, .163f, .206f));
        m.Loft(Ink, 10, new(1.278f, .246f, .297f), new(1.413f, .331f, .383f, -.02f),
            new(1.567f, .241f, .239f, -.058f));
        m.Tube(0, .89f, 0, .291f, .261f, .143f, Leather, 12, 1.23f);
        m.Tube(0, .921f, 0, .295f, .281f, .067f, Ribbon, 12, 1.23f);
        m.Box(.276f, .954f, 0, .07f, .097f, .129f, trim);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Trim(new(.189f, 1.394f, .291f * s), new(.284f, 1.221f, 0),
                new(.223f, 1.021f, -.134f * s), .033f, armor ? trim : Leather);
            Vector3 knot = new(-.249f, .952f, .114f * s);
            m.Trim(knot, new(-.51f, .913f + .053f * s, .268f * s),
                new(-.9f - .106f * s, .748f - .121f * s, .34f * s), .069f, Ribbon);
            if (armor) Shoulder(m, s, trim, role == Role.King);
            else
            {
                m.Loft(0x53475d, 8, new(1.2f, .196f, .21f, .015f, .397f * s),
                    new(1.373f, .203f, .186f, 0, .374f * s), new(1.521f, .128f, .083f, -.085f, .421f * s));
                m.Trim(new(-.114f, 1.337f, .213f * s), new(-.276f, 1.493f, .34f * s),
                    new(-.36f, 1.517f, .422f * s), .085f, 0x625267);
            }
        }
        if (role == Role.Weaver) { WeaverDress.Robe(m); return; }
        // A ragged silhouette for the knife ghosts, rectangular lamellae for the guards.
        for (int i = -4; i <= 4; i++)
        {
            float a = i * .65f;
            Vector3 Hem(float side, float t)
            {
                float v = a + side * .323f;
                float length = (armor ? .44f : .52f + .11f * Sin(i * 5)) + .066f * Cos(a);
                float trail = armor ? .082f : .364f;
                return new(-Cos(v) * (.272f + .203f * t) - trail * t * t, .908f - length * t,
                    Sin(v) * (.329f + .244f * t));
            }
            var p = Hem(-1, 0); var q = Hem(1, 0);
            var r = Hem(1, 1); var h = Hem(-1, 1);
            int c = i % 2 == 0 ? robe : Ink;
            m.Quad(p, q, r, h, c);
            if (armor)
            {
                m.Trim(p, h, r, .021f, trim);
                m.Rod(r, q, .012f, .015f, trim, 4);
                m.Quad(Hem(-1, .61f), Hem(1, .61f), Hem(1, .68f), Hem(-1, .68f), Leather);
            }
            else m.Tri(h, r, Hem(.4f, 1.26f), c);
        }
    }

    static void Shoulder(Shapes m, int s, int trim, bool king)
    {
        m.Finish = Shapes.Surface.Brass;
        for (int k = 0; k < 3; k++)
        {
            float z = s * (.492f - .043f * k);
            float y = 1.147f + k * .103f;
            m.Loft(king ? 0x734832 : 0x363144, 9, new(y, .252f, .209f, 0, z),
                new(y + .084f, .244f, .202f, 0, z), new(y + .154f, .2f, .163f, 0, z));
            m.Tube(0, y, z, .264f, .257f, .035f, trim, 10, .86f);
        }
        m.Oval(new(0, 1.477f, .402f * s), .206f, .127f, .172f, king ? 0xe0a144 : 0x75604a);
        m.Gem(.219f, 1.402f, .401f * s, .068f, .096f, 1, trim);
        m.Trim(new(-.247f, 1.39f, .505f * s), new(-.098f, 1.556f, .566f * s),
            new(.097f, 1.503f, .552f * s), .036f, trim);
        m.Finish = Shapes.Surface.Solid;
    }

    public static void Face(Shapes m, Role role)
    {
        bool king = role == Role.King, mage = role == Role.Caster;
        m.Loft(Ink, 12, new(-.258f, .225f, .239f, -.104f), new(-.089f, .291f, .297f, -.062f),
            new(.111f, .26f, .264f, -.041f), new(.254f, .18f, .206f, -.079f), new(.307f, .092f, .09f, -.132f));
        m.Finish = Shapes.Surface.Porcelain;
        m.Loft(Bone, 14, new(-.234f, .057f, .052f, .249f), new(-.147f, .113f, .124f, .214f),
            new(.03f, .124f, .222f, .205f), new(.151f, .128f, .231f, .173f), new(.251f, .101f, .147f, .112f),
            new(.275f, .064f, .093f, .088f));
        m.Finish = Shapes.Surface.Solid;
        if (king)
        {
            m.Trim(new(.186f, .246f, 0), new(.334f, .016f, .034f), new(.317f, -.169f, 0), .032f, 0xf43a17);
            return;
        }
        if (role == Role.Weaver) WeaverDress.Mask(m);
        else if (mage)
        {
            m.Loft(0x90304b, 14, new(.136f, .519f, .519f), new(.213f, .458f, .458f),
                new(.314f, .302f, .302f), new(.482f, .088f, .088f));
            m.Tube(0, .117f, 0, .53f, .515f, .041f, 0xf0b157, 14);
            m.Oval(new(0, .473f, 0), .107f, .099f, .107f, 0xc865c2);
        }
        m.Trim(new(.171f, .257f, 0), new(.299f, .155f, 0), new(.343f, .054f, 0), .047f, Vermilion);
        for (int s = -1; s <= 1; s += 2)
        {
            if (role != Role.Weaver && !mage)
            {
                var basePoint = new Vector3(.163f, .144f, s * .172f);
                var mid = new Vector3(.097f, .332f, s * .26f);
                var tip = new Vector3(-.047f, .505f, s * .357f);
                m.Rod(basePoint, mid, .093f, .049f, 0xe8bd88);
                m.Rod(mid, tip, .05f, .006f, Bone);
                m.Trim(new(.282f, .104f, .098f * s), basePoint, mid, .031f, Vermilion);
            }
            m.Trim(new(.336f, .011f, s * .017f), new(.327f, .037f, s * .09f), new(.246f, .102f, s * .207f), .043f, Ink);
            m.Gem(.35f, .036f, s * .091f, .022f, .028f, 1, 0xff4418, 5);
            m.Trim(new(.269f, -.017f, .188f * s), new(.304f, -.058f, .114f * s),
                new(.302f, -.169f, .068f * s), .024f, Vermilion);
            m.Trim(new(-.124f, .138f, .211f * s), new(-.297f, .199f, .139f * s),
                new(-.433f, .296f, .181f * s), .088f, 0x433548);
        }
    }
}

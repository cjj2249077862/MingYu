using Godot;
using static System.MathF;

static class GuardWeapons
{
    const int Bronze = 0xbb7830, Gold = 0xf3c066, Steel = 0xa3afbe, Edge = 0xfff6db;

    public static ArrayMesh Make(Role role)
    {
        if (role == Role.Weaver) return WeaverDress.Fan();
        var m = new Shapes();
        if (role is Role.Pike or Role.Elite or Role.Caster) Pole(m, role);
        else Sword(m, role == Role.King);
        return m.Bake();
    }

    static void Pole(Shapes m, Role role)
    {
        m.Tube(0, -.64f, 0, .043f, .052f, 2.56f, 0x743923);
        m.Finish = Shapes.Surface.Brass;
        for (int i = 0; i < 4; i++) m.Tube(0, -.64f + .785f * i, 0, .063f, .061f, .106f, Bronze);
        m.Tube(0, 1.79f, 0, .067f, .088f, .217f, Gold);
        if (role == Role.Caster)
        {
            m.Gem(0, 2.06f, 0, .178f, .272f, 1, 0xf184f2, 10);
            for (int s = -1; s <= 1; s += 2)
                m.Trim(new(0, 1.81f, 0), new(.224f * s, 2.045f, 0), new(.074f * s, 2.36f, 0), .043f, Gold);
            return;
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 root = new(0, 1.94f, 0), tip = new(0, 2.48f, 0);
            var spine = new Vector3(0, 2.081f, .049f * s);
            var left = new Vector3(-.138f, 2.055f, 0);
            var right = new Vector3(.138f, 2.055f, 0);
            m.Tri(root, left, spine, Steel); m.Tri(root, right, spine, Gold);
            m.Tri(left, tip, spine, Edge); m.Tri(right, tip, spine, Steel);
            m.Finish = Shapes.Surface.Silk;
            m.Trim(new(0, 1.87f, 0), new(-.091f, 1.741f, .093f * s),
                new(-.234f, 1.449f, .077f * s), .062f, 0xf4341c);
            m.Finish = Shapes.Surface.Brass;
        }
    }

    static void Sword(Shapes m, bool king)
    {
        float h = king ? 1.89f : .94f;
        m.Tube(0, -.264f, 0, .052f, .068f, .524f, 0x55312a);
        m.Finish = Shapes.Surface.Brass;
        m.Tube(0, -.298f, 0, .075f, .08f, .088f, Bronze);
        m.Loft(Bronze, 10, new(.172f, .15f, .078f), new(.216f, .245f, .116f), new(.274f, .198f, .087f));
        m.Tube(0, .235f, 0, .236f, .236f, .033f, Gold, 10, .491f);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 P(float x, float y, float z) => new(x * h, .25f + y * h, z * s);
            var a = P(-.088f, 0, .042f); var b = P(-.112f, .916f, .042f);
            var c = P(.137f, 1, 0); var d = P(.114f, 0, 0);
            var e = P(.057f, 0, .05f); var f = P(.085f, .958f, .05f);
            m.Quad(a, b, f, e, king ? 0x433652 : Steel);
            m.Quad(e, f, c, d, king ? 0xff4819 : Edge);
            m.Tri(b, c, f, king ? Gold : Edge);
            m.Quad(a, b, P(-.112f, .916f, 0), P(-.088f, 0, 0), Bronze);
            if (king)
                for (int i = 1; i < 6; i++) m.Gem(0, .32f + i * .244f, s * .058f, .056f, .093f, .54f, Gold, 5);
        }
    }
}

using Godot;
using static System.MathF;

static class WeaverDress
{
    const int Ink = 0x28152e, Lacquer = 0xc72149, Gold = 0xffbf58, Jade = 0x51dbc6;
    public static void Robe(Shapes m)
    {
        m.Tube(0, .27f, 0, .52f, .31f, .6f, 0x76234e, 10, 1.16f);
        m.Tube(0, .26f, 0, .52f, .51f, .07f, Gold, 10, 1.16f);
        m.Tube(0, 1.23f, 0, .51f, .29f, .24f, 0xdf355d, 8, 1.36f);
        m.Tube(0, 1.21f, 0, .53f, .51f, .05f, Gold, 8, 1.36f);
        for (int side = -1; side <= 1; side += 2)
        {
            float s = side;
            m.Rod(new(.22f, 1.39f, .3f * s), new(.31f, .91f, 0), .046f, .056f, Gold);
            m.Gem(.34f, 1.11f, .12f * s, .07f, .086f, 1, Jade);
            m.Rod(new(-.25f, 1.38f, .26f * s), new(-.62f, .42f, .55f * s), .163f, .258f, 0xcc2a4e, 5, .5f);
        }
    }

    public static void Mask(Shapes m)
    {
        m.Tube(-.046f, .14f, 0, .39f, .33f, .22f, Ink, 8, 1.3f);
        m.Tube(-.046f, .19f, 0, .4f, .4f, .055f, Gold, 8, 1.3f);
        for (int j = -2; j <= 2; j++)
        {
            float z = j * .18f, height = .59f - Abs(j) * .074f;
            m.Rod(new(.12f, .24f, z), new(.08f, height, z * 1.36f), .09f, .052f, Gold, 6);
            m.Gem(.08f, height, z * 1.36f, .099f, .11f, 1, j == 0 ? Jade : 0xff355a);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            m.Rod(new(.333f, .003f, .044f * s), new(.253f, .127f, .221f * s), .027f, .051f, Lacquer, 5);
            m.Rod(new(.094f, .3f, .38f * s), new(.11f, -.183f, .42f * s), .026f, .026f, Gold);
            m.Gem(.11f, -.18f, .42f * s, .072f, .112f, 1, Jade);
            // A pair of long pheasant plumes sweeps back over the shoulders.
            Vector3 p = new(-.08f, .42f, .24f * s);
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                Vector3 q = new(-.08f - t * 1.21f, .42f + .33f * Sin(t * PI) - .57f * t * t, s * (.24f + t * .52f));
                m.Rod(p, q, .047f, .04f, i % 3 == 0 ? Gold : Ink, 5);
                p = q;
            }
            m.Gem(p.X, p.Y, p.Z, .09f, .118f, 1, 0xff4874);
        }
    }

    public static ArrayMesh Fan()
    {
        var m = new Shapes();
        m.Tube(0, -.24f, 0, .048f, .05f, .67f, Gold);
        // Ribs open in the local YZ plane. Both faces are visible in a sweep.
        Vector3 Ray(float a) => new(0, Cos(a), Sin(a));
        for (int i = 0; i < 10; i++)
        {
            var a = Ray(-1.05f + i * .21f);
            var b = Ray(-1.05f + (i + 1) * .21f);
            m.Quad(a * .36f, a * 1.09f, b * 1.09f, b * .36f, i % 2 == 0 ? Lacquer : 0xff6270);
            m.Quad(a * .73f, a * .83f, b * .83f, b * .73f, 0xffdfae);
            m.Rod(a * .14f, a * 1.12f, .021f, .013f, Gold, 4);
            m.Rod(a * 1.08f, b * 1.08f, .036f, .036f, Ink, 4);
        }
        return m.Bake();
    }

    public static EnemyPose Conduct(PuppetShow show)
    {
        float lift = Mathf.SmoothStep(0, .37f, show.Progress);
        float snap = Mathf.SmoothStep(.78f, 1, show.Progress);
        float sweep = show.Cue == StageCue.Sever ? 1 : -1;
        return new(1, new(0, lift * .075f, 0), new(.1f, sweep * (.48f * lift - .78f * snap), -.07f),
            new(.17f + .46f * snap, 1.34f + .52f * lift - .77f * snap, .66f),
            new(.54f - .4f * lift, 1.39f, -.64f), new(.09f, 1.14f, -.33f - .83f * snap), .43f, false);
    }
}

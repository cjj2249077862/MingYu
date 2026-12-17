using Godot;
using static System.MathF;

sealed class BronzeBell
{
    readonly Node3D bell, inlay;
    public Vector3 Center => bell.Position;
    readonly Node3D[] links = new Node3D[10];
    public BronzeBell(Node3D parent)
    {
        var m = new Shapes();
        m.Tube(0, -.531f, 0, .519f, .337f, .815f, 0x634330, 14);
        m.Tube(0, .275f, 0, .34f, .169f, .156f, 0x80563a, 14);
        m.Tube(0, -.6f, 0, .595f, .495f, .17f, 0x3d2b2b, 14);
        m.Tube(0, -.604f, 0, .62f, .62f, .035f, 0xffb135, 14);
        m.Tube(0, -.31f, 0, .495f, .462f, .114f, 0xf0a12e, 14);
        m.Tube(0, .102f, 0, .409f, .389f, .102f, 0xed9823, 14);
        m.Tube(0, .41f, 0, .167f, .16f, .078f, 0xf7bd43, 10);
        for (int i = 0; i < 8; i++)
        {
            Vector3 Hook(float a) => new(.14f * Cos(a), .584f + .14f * Sin(a), 0);
            m.Rod(Hook(i * Tau / 8), Hook((i + 1) * Tau / 8), .048f, .048f, 0xc98933, 5);
        }
        for (int i = 0; i < 3; i++) for (int j = 0; j < 6; j++)
        {
            Vector3 Crack(int n) => new Vector3((n % 2 - .5f) * .124f, .24f - .13f * n, .362f + n * .029f).Rotated(Vector3.Up, 2.094f * i);
            m.Rod(Crack(j), Crack(j + 1), .02f, .023f, 0xffda54, 4, 1, 1.28f);
        }
        bell = Shapes.Attach(parent, m.Bake());
        inlay = Shapes.Attach(bell, GoldInlay());
        inlay.Visible = false;
        m = new(); m.Tube(0, 0, 0, .047f, .047f, 1, 0x352734, 5); m.Tube(0, .05f, 0, .075f, .073f, .37f, 0x9c652e, 6);
        var link = m.Bake();
        for (int i = 0; i < links.Length; i++) links[i] = Shapes.Attach(parent, link);
    }
    static ArrayMesh GoldInlay()
    {
        var m = new Shapes();
        const int gold = 0xffdf7b;
        for (int i = 0; i < 10; i++)
        {
            float a = i * Tau / 10;
            Vector3 Rim(float offset, float y)
            {
                float r = .422f - .225f * y;
                return new(r * Cos(a + offset), y, r * Sin(a + offset));
            }
            var top = Rim(0, .11f);
            var bottom = Rim(0, -.22f);
            foreach (float side in new[] { -.16f, .16f })
            {
                var mid = Rim(side, -.055f);
                m.Rod(top, mid, .022f, .025f, gold, 4, 1, 1.6f);
                m.Rod(mid, bottom, .025f, .022f, gold, 4, 1, 1.6f);
            }
        }
        m.Tube(0, -.57f, 0, .617f, .59f, .054f, gold, 14, 1, 1.6f);
        m.Tube(0, .15f, 0, .41f, .404f, .036f, gold, 14, 1, 1.5f);
        return m.Bake();
    }
    public void Place(Vector3 hand, Vector3 center, Vector2 dir, float tilt, bool energized)
    {
        inlay.Visible = energized;
        bell.Position = center; bell.Rotation = new(0, -Atan2(dir.Y, dir.X), tilt);
        var end = bell.Transform * new Vector3(0, .647f, 0);
        float slack = .21f * Max(0, 1.7f - hand.DistanceTo(end));
        Vector3 a = hand;
        for (int i = 0; i < links.Length; i++)
        {
            float t = (i + 1f) / links.Length; var b = hand.Lerp(end, t) - Vector3.Up * (Sin(t * PI) * slack);
            Figure.Span(links[i], a, b); a = b;
        }
    }
}

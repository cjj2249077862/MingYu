using Godot;
using static System.MathF;

// Local +Y points to the suspension loop, -Y points out of the open mouth.
static class BellFoundry
{
    const int Dark = 0x482a23, Patina = 0x81502e, Edge = 0xe0a449, Gold = 0xffcd68;
    const int Count = 32;

    public static ArrayMesh Cast()
    {
        var m = new Shapes { Finish = Shapes.Surface.Brass };
        // Each pair of radius/height samples defines a section of the turned
        // profile, including the inside and the rolled lower rim.
        Shell(m, .122f, .398f, .327f, .287f, Patina);
        Shell(m, .327f, .287f, .374f, .168f, 0x926031);
        Shell(m, .374f, .168f, .434f, -.175f, 0x976438);
        Shell(m, .434f, -.175f, .503f, -.392f, Patina);
        Shell(m, .503f, -.392f, .605f, -.556f, 0x854927);
        Shell(m, .605f, -.556f, .622f, -.594f, Edge);
        Shell(m, .622f, -.594f, .53f, -.597f, Gold);
        m.Finish = Shapes.Surface.Solid;
        Shell(m, .53f, -.597f, .421f, -.398f, 0x472523);
        Shell(m, .421f, -.398f, .314f, -.038f, 0x261922);
        m.Tube(0, -.044f, 0, .317f, .305f, .17f, 0x1f1420, Count);
        m.Tube(0, -.419f, 0, .062f, .045f, .39f, Dark);
        m.Oval(new(0, -.465f, 0), .136f, .109f, .136f, 0x98602b, 14);
        m.Finish = Shapes.Surface.Brass;
        Lip(m, .548f, -.479f, .021f, Dark);
        Lip(m, .509f, -.391f, .022f, Gold);
        Lip(m, .464f, -.224f, .016f, Edge);
        Lip(m, .444f, -.185f, .01f, Dark);
        Lip(m, .391f, .113f, .017f, Edge);
        Lip(m, .37f, .185f, .018f, Dark);
        Lip(m, .343f, .264f, .019f, Gold);
        m.Tube(0, .34f, 0, .245f, .177f, .066f, Dark, 20);
        m.Tube(0, .391f, 0, .19f, .166f, .077f, Edge, 20);
        Loop(m, new(0, .571f, 0), Vector3.Right, .147f, .137f, .044f, .047f, Edge, 16);
        Relief(m, false);
        return m.Bake();
    }

    static void Shell(Shapes m, float r, float y, float r2, float y2, int color)
    {
        Vector3 P(float a) => new(Cos(a), 0, Sin(a));
        for (int i = 0; i < Count; i++)
        {
            var u = P(i * Tau / Count); var v = P((i + 1) * Tau / Count);
            var nu = (u * (y - y2) + Vector3.Up * (r2 - r)).Normalized();
            var nv = (v * (y - y2) + Vector3.Up * (r2 - r)).Normalized();
            m.Smooth(u * r + Vector3.Up * y, v * r + Vector3.Up * y, v * r2 + Vector3.Up * y2, u * r2 + Vector3.Up * y2,
                nu, nv, nv, nu, color);
        }
    }

    static void Lip(Shapes m, float r, float y, float size, int color)
    {
        Shell(m, r - size, y + size, r + size, y, color);
        Shell(m, r + size, y, r - size * .58f, y - size, color);
    }

    static void Relief(Shapes m, bool lit)
    {
        int bright = lit ? 0xffed86 : Edge;
        for (int i = 0; i < 10; i++)
        {
            float a = i * Tau / 10;
            Vector3 At(float offset, float y, float dr = 0)
            {
                float r = .407f - .198f * y + dr + (lit ? .013f : 0);
                return new(r * Cos(a + offset), y, r * Sin(a + offset));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Trim(At(0, .101f), At(.18f * s, -.048f), At(0, -.183f), .023f, bright);
                if (!lit) m.Trim(At(0, -.189f), At(.131f * s, -.253f, .013f), At(.188f * s, -.346f, .029f), .023f, Dark);
            }
            var pearl = At(0, -.037f);
            m.Gem(pearl.X, pearl.Y, pearl.Z, .041f, .061f, 1, lit ? bright : Dark, 6);
            if (lit) continue;
            var stud = At(PI / 10, -.303f, .028f);
            m.Gem(stud.X, stud.Y, stud.Z, .033f, .046f, 1, Gold, 6);
        }
    }

    public static ArrayMesh Inlay()
    {
        var m = new Shapes { Finish = Shapes.Surface.Lantern };
        Relief(m, true);
        Lip(m, .614f, -.579f, .021f, 0xffdd54);
        Lip(m, .398f, .097f, .013f, Gold);
        return m.Bake();
    }

    public static ArrayMesh Link(float turn)
    {
        var m = new Shapes { Finish = Shapes.Surface.Brass };
        Loop(m, Vector3.Up * .5f, new(Cos(turn), 0, Sin(turn)), .071f, .591f, .03f, .134f, 0x9c662e, 12);
        return m.Bake();
    }

    // Elliptical tube. The chain runs from hand to hook on local 0..1,
    // with a slight overlap at each end for the next perpendicular link.
    static void Loop(Shapes m, Vector3 center, Vector3 side, float rx, float ry, float width, float depth, int color, int steps)
    {
        var binormal = side.Cross(Vector3.Up);
        Vector3 Point(float t, float a)
        {
            var radius = Cos(a);
            return center + side * ((rx + width * radius) * Cos(t)) + Vector3.Up * ((ry + depth * radius) * Sin(t))
                + binormal * (width * Sin(a));
        }
        for (int i = 0; i < steps; i++)
            for (int j = 0; j < 6; j++)
            {
                float t = i * Tau / steps, u = (i + 1) * Tau / steps, a = j * Tau / 6, b = (j + 1) * Tau / 6;
                m.Quad(Point(t, a), Point(t, b), Point(u, b), Point(u, a), j is 0 or 5 ? color : Dark);
            }
    }
}

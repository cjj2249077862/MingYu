using Godot;
using static System.MathF;

internal sealed partial class Arena
{
    // Each rib is a shallow glazed roll along a rising tiled roof. The eave
    // curves up at its corners. The same section also runs down the alley.
    void StreetTileRoof(float x, float z, float h, float width, float depth, bool lateral)
    {
        Vector3 At(float u, float y, float v) => lateral ? new(x + v, h + y, z + u) : new(x + u, h + y, z + v);
        int count = (int)Ceiling(width / .294f);
        float step = width / count;
        foreach (int side in Sides)
        {
            Vector3 Tile(float u, float t)
            {
                float peak = .53f * Pow(Abs(u) * 2f / width, 5f);
                return At(u, 1.07f * (1 - t) * (1 - t) + peak * (.32f + .68f * t), side * depth * .5f * t);
            }
            for (int i = 0; i < count; i++)
            {
                float u = step * i - width * .5f;
                float v = u + step * .5f;
                for (int k = 0; k < 4; k++)
                {
                    float t = k * .25f, end = t + .25f;
                    var a = Tile(u, t); var b = Tile(u + step, t);
                    var c = Tile(u + step, end); var d = Tile(u, end);
                    m.Quad(a, b, c, d, 0x20283d);
                    // The lapped roll retains its rounded silhouette at the lip.
                    var apex = Tile(v, t);
                    var rim = Tile(v, end);
                    m.Rod(apex, rim, .113f, .143f, i % 3 == 0 ? 0x374e71 : 0x324363, 8);
                    if (k != 3) continue;
                    var edge = rim + (lateral ? Vector3.Right : Vector3.Back) * (.055f * side);
                    m.Rod(rim, edge, .144f, .134f, 0x202738, 8);
                    if (i % 3 == 0) m.Rod(edge, edge + (edge - rim) * .64f, .09f, .072f, 0xb6793e, 8);
                }
            }
            var corner = Tile(side * width * .5f, 1);
            var ridge = Tile(side * width * .5f, 0);
            var middle = Tile(side * width * .5f, .55f);
            m.Rod(ridge, middle, .203f, .217f, 0x1a2a40);
            m.Rod(middle, corner, .217f, .195f, 0x1a2a40);
            m.Gem(corner.X, corner.Y + .035f, corner.Z, .159f, .152f, 1, Gold, 8);
        }
        m.Rod(At(-width * .52f, 1.19f, 0), At(width * .52f, 1.19f, 0), .231f, .231f, 0x202b4a, 10);
    }

    void Awning(float x, float z, float width, float h)
    {
        m.Finish = Shapes.Surface.Silk;
        Vector3 At(float u, float t)
        {
            float arc = 1 - u * u;
            return new(x + u * width * .5f, h - arc * .24f - .37f * t - .11f * Sin(t * PI)
                + .06f * Cos(u * PI * 6), z + t * .96f);
        }
        for (int i = 0; i < 24; i++)
        {
            float u = i / 12f - 1, v = (i + 1) / 12f - 1;
            for (int j = 0; j < 3; j++)
            {
                float t = j / 3f, end = (j + 1) / 3f;
                m.Quad(At(u, t), At(v, t), At(v, end), At(u, end), 0x273b6b, .86f + .11f * Cos(1.6f * i));
            }
            var a = At(u, 1); var b = At(v, 1);
            float length = .12f + (i % 4 == 1 || i % 4 == 2 ? .071f : 0);
            m.Quad(a, b, b - Vector3.Up * length, a - Vector3.Up * length, 0x253058);
            m.Rod(a - Vector3.Up * length, b - Vector3.Up * length, .022f, .022f, 0xdb8a43, 4);
            if (i % 4 == 0) m.Rod(a, a - Vector3.Up * .42f, .024f, .044f, 0xffad45, 5);
        }
        m.Finish = Shapes.Surface.Solid;
    }

    void PaperParasol(float x, float z, float height, float radius, bool blue)
    {
        int silk = blue ? 0x136f78 : 0xdc391f;
        Vector3 At(float angle, float t)
        {
            float lift = 1 - t * t * .66f - .34f * t;
            return new(x + Cos(angle) * radius * t, height + lift * .59f, z + Sin(angle) * radius * t);
        }
        m.Tube(x, 0, z, .084f, .053f, height + .67f, Wood);
        m.Finish = Shapes.Surface.Silk;
        for (int i = 0; i < 28; i++)
        {
            float a = i * Tau / 28, b = (i + 1) * Tau / 28;
            var p = At(a, 0);
            int tint = i % 7 < 2 && blue ? 0xdb4924 : silk;
            m.Tri(p, At(a, .48f), At(b, .48f), tint);
            m.Quad(At(a, .48f), At(b, .48f), At(b, 1), At(a, 1), tint, i % 2 == 0 ? .98f : .91f);
            m.Rod(p, At(a, .48f), .014f, .016f, 0xfdc174, 4);
            m.Rod(At(a, .48f), At(a, 1.03f), .014f, .019f, 0xd09552, 4);
            m.Rod(At(a, .92f), At(b, .92f), .026f, .026f, Gold, 4);
            if (i % 7 == 4)
            {
                var center = At(a, .72f) + Vector3.Up * .04f;
                for (int j = 0; j < 5; j++)
                {
                    float petal = j * Tau / 5;
                    var bud = center + new Vector3(Cos(petal) * .101f, 0, Sin(petal) * .101f);
                    m.Rod(center, bud, .074f, .085f, 0xffd78b, 6);
                }
            }
        }
        m.Finish = Shapes.Surface.Solid;
        m.Tube(x, height + .56f, z, .19f, .12f, .17f, 0x493445);
        m.Tube(x, height + .72f, z, .12f, .081f, .053f, Gold);
    }
}

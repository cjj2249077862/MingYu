using Godot;
using static Figure;
using static System.MathF;

// Quiet wayfinding at foot level. No gold rings that might be read as a skill.
internal sealed partial class Arena
{
    void MarketPaving(Battlefield field)
    {
        bool crossroads = field.Site == Site.Crossroads;
        float junction = crossroads ? -field.Z + 4.55f : 0;
        float span = field.X - .12f;

        void Run(Vector2 start, Vector2 axis, float length)
        {
            var across = axis.Orthogonal();
            Vector3 At(float u, float v, float y) => W(start + axis * u + across * v, y);
            m.Finish = Shapes.Surface.Paver;
            const float pitch = .3125f;
            int count = (int)Ceiling(length / pitch);
            float gap = length / count;
            Beam(start, start + axis * length, .003f, 1.53f, 0x243449);
            for (int i = 0; i < count; i++)
            {
                float x = i * gap;
                // Paired chevrons, clipped at the ends of each run.
                for (int j = 0; j < 4; j++)
                {
                    float z = (j - 2) * .31f;
                    float l = x + (j % 2) * gap;
                    float r = x + (1 - j % 2) * gap;
                    if (i + 1 == count) continue;
                    const float inset = .008f;
                    var a = At(l + inset, z + inset, .009f);
                    var b = At(l + gap - inset, z + inset, .009f);
                    var c = At(r + gap - inset, z + .31f - inset, .009f);
                    var d = At(r + inset, z + .31f - inset, .009f);
                    m.Quad(a, b, c, d, 0x435062, F(.85f, 1.03f));
                    m.Quad(a, b, b.Lerp(c, .064f), a.Lerp(d, .064f), 0x596577);
                }
                foreach (int sign in Sides)
                {
                    if ((i & 1) != 0) continue;
                    float end = Min(length, x + gap * 2 - .018f);
                    float v = sign * .635f;
                    m.Quad(At(x, v, .009f), At(end, v, .009f),
                        At(end, v + sign * .113f, .009f), At(x, v + sign * .113f, .009f), 0x637084, F(.74f, .97f));
                }
            }
            m.Finish = Shapes.Surface.Solid;
        }
        Run(new(-span, junction), Vector2.Right, span * 2);
        if (crossroads) Run(new(0, junction - .77f), Vector2.Up, 10);
        else
        {
            foreach (int sign in Sides)
                Beam(new(-span, sign * 5.3f), new(span, sign * 5.3f), .007f, .077f, 0x817357);
        }
        void Drain(float x, float z, float angle)
        {
            var dir = Vector2.FromAngle(angle);
            m.Box(x, .012f, z, 1.02f, .002f, .5f, 0x273040, angle);
            m.Box(x, .015f, z, .943f, .003f, .417f, 0x9a703f, angle);
            m.Box(x, .018f, z, .873f, .003f, .339f, 0x1a2028, angle);
            for (int i = -3; i <= 3; i++)
            {
                var p = new Vector2(x, z) + dir * (i * .113f);
                m.Box(p.X, .021f, p.Y, .052f, .003f, .345f, 0xc19658, angle);
            }
        }
        foreach (int sign in Sides)
        {
            Drain(sign * 8.6f, junction - .22f, 0);
            Drain(sign * (span - .52f), 4.8f, PI / 2);
        }
        if (crossroads) Drain(-.88f, -field.Z + 1.68f, PI / 2);
    }

    static readonly int[] Sides = [-1, 1];

    void RedMaple(Vector2 at, float angle, float size)
    {
        int tint = rng.Next(5) switch { 0 => 0xd97231, 1 => 0xe85025, _ => 0xc03924 };
        var mid = W(at, .029f);
        for (int j = -2; j <= 2; j++)
        {
            float a = j * .986f + angle;
            var u = Vector2.FromAngle(a) * size * (1 - .14f * Abs(j));
            var tip = W(at + u, .038f);
            var fan = u.Orthogonal() * .23f;
            m.Tri(mid, tip, W(at + u * .49f + fan, .034f), tint, 1.16f);
            m.Tri(mid, tip, W(at + u * .49f - fan, .034f), tint, .92f);
        }
        var tail = Vector2.FromAngle(angle) * size;
        m.Tri(mid, W(at - tail * .79f, .027f), W(at + tail.Orthogonal() * .061f, .032f), 0x692826);
    }
}

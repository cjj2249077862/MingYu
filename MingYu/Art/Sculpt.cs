using Godot;
using System;
using static System.MathF;

// Contoured sections for the body, flared bronze, carved masks and small
// ceramics. The rig only needs to know which joint each rigid mesh belongs to.
static class Sculpt
{
    public readonly record struct Ring(float Y, float Width, float Depth, float X = 0, float Z = 0)
    {
        public Vector3 Center => new(X, Y, Z);
        public Vector3 At(float a) => Center + new Vector3(Width * Cos(a), 0, Depth * Sin(a));
    }

    public static void Loft(this Shapes m, int color, int count, params ReadOnlySpan<Ring> rings)
    {
        Span<Vector3> lower = stackalloc Vector3[count + 1], upper = stackalloc Vector3[count + 1];
        Span<Vector3> n0 = stackalloc Vector3[count + 1], n1 = stackalloc Vector3[count + 1];
        for (int row = 0; row < rings.Length; row++)
        {
            var section = rings[row];
            var prev = row == 0 ? section : rings[row - 1];
            var next = row + 1 == rings.Length ? section : rings[row + 1];
            for (int i = 0; i <= count; i++)
            {
                float a = Tau * i / count;
                upper[i] = section.At(a);
                var tangent = new Vector3(-section.Width * Sin(a), 0, section.Depth * Cos(a));
                n1[i] = (next.At(a) - prev.At(a)).Cross(tangent).Normalized();
                if (i == 0) continue;
                if (row == 0) m.Tri(section.Center, upper[i - 1], upper[i], color, .76f);
                else
                {
                    float shade = .87f + .13f * row / (rings.Length - 1);
                    m.Smooth(lower[i - 1], lower[i], upper[i], upper[i - 1], n0[i - 1], n0[i], n1[i], n1[i - 1], color, shade);
                    if (row + 1 == rings.Length) m.Tri(section.Center, upper[i], upper[i - 1], color);
                }
            }
            upper.CopyTo(lower);
            n1.CopyTo(n0);
        }
    }

    public static void Oval(this Shapes m, Vector3 p, float w, float h, float d, int color, int steps = 10)
    {
        m.Loft(color, steps,
            new(p.Y - h, w * .19f, d * .19f, p.X, p.Z), new(p.Y - h * .68f, w * .76f, d * .76f, p.X, p.Z),
            new(p.Y, w, d, p.X, p.Z), new(p.Y + h * .68f, w * .76f, d * .76f, p.X, p.Z),
            new(p.Y + h, w * .19f, d * .19f, p.X, p.Z));
    }

    // A strip of trim or a lock of hair running through three control points.
    public static void Trim(this Shapes m, Vector3 a, Vector3 b, Vector3 c, float r, int color)
    {
        m.Rod(a, b, r * .52f, r, color, 5);
        m.Rod(b, c, r, r * .26f, color, 5);
    }
}

using Godot;
using System.Collections.Generic;
using static System.MathF;

// A short ribbon in world space, built from actual bell positions. The depth
// buffer lets the ribbon pass behind the hero and through a crowd.
sealed class BellTrail
{
    readonly record struct Point(float Age, Vector3 Center, Vector3 Width);
    readonly List<Point> points = new(12);
    readonly List<Point> curve = new(40);
    readonly ImmediateMesh mesh = new();
    readonly StandardMaterial3D paint = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        VertexColorUseAsAlbedo = true
    };
    int stroke = -1;
    public BellTrail(Node3D root) => Shapes.Attach(root, mesh, shadow: false);

    public void Clear()
    {
        if (points.Count > 0) { points.Clear(); mesh.ClearSurfaces(); }
        stroke = -1;
    }

    public void Sample(Fighter h, Vector3 center, Vector2 dir)
    {
        if (h.Action is not (Move.Swing or Move.Heavy)) { Clear(); return; }
        int current = h.Action == Move.Heavy ? 3 : h.Chain;
        bool sweep = current < 2;
        float age = h.Age, end = sweep ? (current == 0 ? .293f : .25f) :
            current == 2 ? Fighter.FinisherTime : Fighter.HeavyTime;
        if (current != stroke || points.Count > 0 && points[^1].Age > age) Clear();
        stroke = current;
        float duration = sweep ? .117f : .102f;
        if (age < (sweep ? .058f : end - .126f) || age >= end + duration) { Clear(); return; }
        if (points.Count > 0 && points[^1].Age == age) return;
        while (points.Count > 0 && age - points[0].Age > duration) points.RemoveAt(0);
        if (age <= end + .016f)
        {
            Vector3 width = sweep ? Figure.W(dir, .18f) : Figure.W(new(-dir.Y, dir.X));
            points.Add(new(age, center, width));
        }
        mesh.ClearSurfaces();
        if (points.Count < 2) return;
        Interpolate();
        float fade = 1 - Mathf.SmoothStep(end, end + duration, age);
        Strip(-.42f, .58f, 0xfa5918, .38f * fade);
        Strip(-.24f, .49f, 0xff8021, .57f * fade);
        Strip(-.05f, .39f, 0xffae30, .64f * fade);
        Strip(.18f, .255f, 0xfff4b5, .99f * fade);
        Strip(-.19f, -.161f, 0xffdc68, .88f * fade);
        Strip(.484f, .53f, 0xffda71, .83f * fade);
    }

    void Interpolate()
    {
        curve.Clear();
        for (int i=0; i<points.Count-1; i++)
        {
            var a = points[System.Math.Max(0,i-1)];
            var b = points[i];
            var c = points[i+1];
            var d = points[System.Math.Min(points.Count-1,i+2)];
            curve.Add(b);
            for (int j=1; j<4; j++)
            {
                float t=j*.25f;
                curve.Add(new(0, b.Center.CubicInterpolate(c.Center, a.Center, d.Center, t),
                    b.Width.CubicInterpolate(c.Width, a.Width, d.Width, t)));
            }
        }
        curve.Add(points[^1]);
    }

    void Strip(float inner, float outer, int color, float strength)
    {
        var c = Shapes.C(color);
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, paint);
        for (int i = 0; i < curve.Count; i++)
        {
            var point = curve[i];
            float t = i / (curve.Count - 1f);
            c.A = strength * (.09f + .91f * Sqrt(t));
            mesh.SurfaceSetColor(c);
            mesh.SurfaceAddVertex(point.Center + point.Width * Mathf.Lerp(outer, inner, Sqrt(t)));
            mesh.SurfaceAddVertex(point.Center + point.Width * outer);
        }
        mesh.SurfaceEnd();
    }
}

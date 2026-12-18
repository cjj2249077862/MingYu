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
    readonly ShaderMaterial paint = new()
    {
        Shader = GD.Load<Shader>("res://Art/Market/FireTrail.gdshader")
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
        Ribbon(fade);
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

    void Ribbon(float fade)
    {
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, paint);
        mesh.SurfaceSetColor(new(1,1,1,fade));
        for (int i = 0; i < curve.Count; i++)
        {
            var p = curve[i];
            float t = i / (curve.Count - 1f);
            var center = p.Center + p.Width * (.29f - .21f*t);
            var half = p.Width * (.69f * Sqrt(t));
            mesh.SurfaceSetUV(new(t,0));
            mesh.SurfaceAddVertex(center - half);
            mesh.SurfaceSetUV(new(t,1));
            mesh.SurfaceAddVertex(center + half);
        }
        mesh.SurfaceEnd();
    }
}

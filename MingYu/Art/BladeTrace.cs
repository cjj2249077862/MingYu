using Godot;
using System.Collections.Generic;

// A short strip of the actual swept weapon. The full reach of the attack is
// drawn independently so dropping a render frame never shortens a strike.
sealed class BladeTrace
{
    readonly record struct Sample(double Time, Vector3 Base, Vector3 Tip);
    readonly List<Sample> points = new(8);
    readonly ImmediateMesh mesh = new();
    static readonly ShaderMaterial Paint = new()
    {
        Shader = GD.Load<Shader>("res://Art/BladeTrace.gdshader"), RenderPriority = 6
    };
    public BladeTrace(Node3D parent) => Shapes.Attach(parent, mesh, shadow: false);

    public void Clear()
    {
        if (points.Count == 0) return;
        points.Clear();
        mesh.ClearSurfaces();
    }

    public void Draw(GuardRig rig, Mob foe, double now)
    {
        if (!foe.Alive || !foe.Guardable || foe.Intent is not (Intent.Strike or Intent.Impact))
        {
            Clear();
            return;
        }
        var tip = rig.Tip;
        var start = rig.Hand.Lerp(tip, foe.Linear ? .70f : .22f);
        points.Add(new(now, start, tip));
        // A full sword arc would read as a second sweep on a straight rush.
        float length = foe.Linear ? .052f : .096f;
        while (now - points[0].Time > length) points.RemoveAt(0);
        mesh.ClearSurfaces();
        if (points.Count < 2) return;

        var origin = rig.Root.Position;
        float fade = foe.Intent == Intent.Impact ? foe.Clock / foe.ImpactDuration : 1;
        mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, Paint);
        mesh.SurfaceSetColor(new(1, 1, 1, fade));
        for (int i = 0; i < points.Count - 1; i++)
        {
            var a = points[System.Math.Max(0, i-1)];
            var b = points[i];
            var c = points[i+1];
            var d = points[System.Math.Min(points.Count-1, i+2)];
            for (int j = 0; j < 3; j++)
            {
                float f = j / 3f;
                Pair(b.Base.CubicInterpolate(c.Base, a.Base, d.Base, f) - origin,
                    b.Tip.CubicInterpolate(c.Tip, a.Tip, d.Tip, f) - origin, (i+f)/(points.Count-1));
            }
        }
        Pair(start - origin, tip - origin, 1);
        mesh.SurfaceEnd();
    }

    void Pair(Vector3 start, Vector3 tip, float t)
    {
        mesh.SurfaceSetUV(new(t, 0));
        mesh.SurfaceAddVertex(start);
        mesh.SurfaceSetUV(new(t, 1));
        mesh.SurfaceAddVertex(tip + (tip-start)*.08f);
    }
}

using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

// Batch rigid pieces and scenery into vertex-coloured meshes. Local +X is forward.
internal sealed class Shapes
{
    readonly SurfaceTool s = new();
    static readonly Vector3 Sun = new Vector3(-.42f, .83f, .35f).Normalized();
    static readonly StandardMaterial3D Paint = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };
    public Shapes() { s.Begin(Mesh.PrimitiveType.Triangles); }
    public static Color C(int rgb, float k = 1) => new(Math.Clamp((rgb >> 16) * k / 255f, 0, 1), Math.Clamp(((rgb >> 8) & 255) * k / 255f, 0, 1), Math.Clamp((rgb & 255) * k / 255f, 0, 1));
    public void Tri(Vector3 a, Vector3 b, Vector3 c, int color, float k = 1)
    {
        s.SetColor(C(color, k)); s.AddVertex(a); s.AddVertex(b); s.AddVertex(c);
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, float k = 1)
    {
        Tri(a, b, c, color, k); Tri(a, c, d, color, k);
    }
    public ArrayMesh Bake()
    {
        s.SetMaterial(Paint); s.Index(); return s.Commit();
    }
    public static MeshInstance3D Attach(Node3D parent, Mesh mesh, Vector3 pos = default)
    {
        var part = new MeshInstance3D { Mesh = mesh, Position = pos, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(part); return part;
    }
    public void Box(float x, float y, float z, float w, float h, float d, int color, float yaw = 0, float top = 1.08f)
    {
        Vector3 center = new(x, y, z), u = new Vector3(Cos(yaw), 0, Sin(yaw)) * (w / 2), v = new Vector3(-Sin(yaw), 0, Cos(yaw)) * (d / 2), j = Vector3.Up * h;
        var a = center - u - v - j * .5f; var b = a + u * 2; var c = b + v * 2; var e = a + v * 2;
        Quad(a + j, b + j, c + j, e + j, color, top); Quad(a, b, c, e, color, .56f);
        Quad(a, b, b + j, a + j, color, .7f); Quad(b, c, c + j, b + j, color, .77f);
        Quad(c, e, e + j, c + j, color, .91f); Quad(e, a, a + j, e + j, color, .96f);
    }
    public void Rod(Vector3 a, Vector3 b, float r, float end, int color, int sides = 8, float depth = 1, float shade = 1)
    {
        Vector3 n = (b - a).Normalized(), right = Abs(n.Y) > .95f ? Vector3.Right : n.Cross(Vector3.Up).Normalized(), f = n.Cross(right).Normalized();
        Vector3 prev = right;
        for (int i = 1; i <= sides; i++)
        {
            var t = i * Tau / sides; var q = right * Cos(t) + f * (Sin(t) * depth);
            float k = .83f + .25f * ((prev + q).Normalized()).Dot(Sun);
            Quad(a + prev * r, a + q * r, b + q * end, b + prev * end, color, k * shade);
            Tri(a, a + q * r, a + prev * r, color, .72f * shade);
            if (end > 0) Tri(b, b + prev * end, b + q * end, color, 1.04f * shade);
            prev = q;
        }
    }
    public void Tube(float x, float y, float z, float r, float upper, float height, int color, int n = 10, float aspect = 1, float shade = 1) =>
        Rod(new(x, y, z), new(x, y + height, z), r, upper, color, n, aspect, shade);
    public void Band(float x, float y, float z, float radius, float thick, int col, int n = 40, float aspect = 1)
    {
        Vector3 p = new(x, y, z), prev = Vector3.Right;
        for (int i = 1; i <= n; i++)
        {
            var u = new Vector3(Cos(i * Tau / n), 0, Sin(i * Tau / n) * aspect);
            Quad(p + prev * radius, p + u * radius, p + u * (radius + thick), p + prev * (radius + thick), col);
            prev = u;
        }
    }
    public void Gem(float x, float y, float z, float r, float h, float depth, int col, int n = 7)
    {
        Vector3 p = new(x, y, z); var a = p + Vector3.Up * h * .32f; var b = p - Vector3.Up * h * .31f;
        Rod(p - Vector3.Up * h, b, r * .32f, r, col, n, depth, .85f); Rod(b, a, r, r * .88f, col, n, depth); Rod(a, p + Vector3.Up * h, r * .88f, r * .39f, col, n, depth, 1.09f);
    }
}

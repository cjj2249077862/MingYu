using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

// Batch rigid pieces and scenery into vertex-coloured meshes. Local +X is forward.
internal sealed class Shapes
{
    // Build indexed arrays in managed memory. One upload per rigid part keeps
    // the cost of assembling a shop independent of its number of individual props.
    readonly List<Vector3> points = new(), normals = new();
    readonly List<Color> colors = new();
    readonly List<Vector2> uv = new();
    readonly List<int> indices = new();
    static readonly Vector3 Sun = new Vector3(-.42f, .83f, .35f).Normalized();

    public enum Surface { Solid, Slate, Canal, Plank, Brass, Silk, Lantern, Porcelain, Paver, Carving, Embers }
    public Surface Finish;
    // UV.y carries the height of the lantern's fixed hook for wind sway.
    public float Hook;
    Vector2 Tag => new(-(int)Finish, Hook);

    public static Color C(int rgb, float k = 1) => new(Math.Clamp((rgb >> 16) * k / 255f, 0, 1), Math.Clamp(((rgb >> 8) & 255) * k / 255f, 0, 1), Math.Clamp((rgb & 255) * k / 255f, 0, 1));
    void Add(Vector3 p, Vector3 normal, Color color, Vector2 tex)
    {
        points.Add(p); normals.Add(normal); colors.Add(color); uv.Add(tex);
    }
    void Face(int n)
    {
        indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
        indices.Add(n); indices.Add(n + 2); indices.Add(n + 3);
    }
    public void Tri(Vector3 a, Vector3 b, Vector3 c, int color, float k = 1)
    {
        var normal = (b - a).Cross(c - a).Normalized();
        int n = points.Count;
        var paint = C(color, k);
        Add(a, normal, paint, Tag); Add(b, normal, paint, Tag); Add(c, normal, paint, Tag);
        indices.Add(n); indices.Add(n + 1); indices.Add(n + 2);
    }
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int color, float k = 1)
    {
        var normal = (b - a).Cross(c - a).Normalized();
        Smooth(a, b, c, d, normal, normal, normal, normal, color, k);
    }
    public void Smooth(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
        Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int color, float k = 1)
    {
        int n = points.Count;
        var paint = C(color, k);
        Add(a, na, paint, Tag); Add(b, nb, paint, Tag);
        Add(c, nc, paint, Tag); Add(d, nd, paint, Tag);
        Face(n);
    }
    // The four corners of an inset painted panel, ordered from top left.
    public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect2 rect, float tint = 1)
    {
        var normal = (b - a).Cross(c - a).Normalized();
        var paint = C(0xffffff, tint);
        int n = points.Count;
        Add(a, normal, paint, rect.Position);
        Add(b, normal, paint, new(rect.End.X, rect.Position.Y));
        Add(c, normal, paint, rect.End);
        Add(d, normal, paint, new(rect.Position.X, rect.End.Y));
        Face(n);
    }
    // The two round motifs share the top half of Inlays.png. Project
    // them as disks in XZ, never as flat squares over the paving joints.
    public void Medallion(Vector3 center, float radius, bool peony, int tint = 0xffffff)
    {
        var col = C(tint);
        var origin = new Vector2(peony ? 2.75f : 2.2495f, .242f);
        int count = radius > 2.5f ? 80 : 44;
        int start = points.Count;
        Add(center, Vector3.Up, col, origin);
        for (int j = 0; j <= count; j++)
        {
            float a = j * Tau / count;
            var dir = Vector2.FromAngle(a);
            var tex = origin + dir * new Vector2(.239f, .234f);
            Add(center + new Vector3(dir.X, 0, dir.Y) * radius, Vector3.Up, col, tex);
            if (j == 0) continue;
            indices.Add(start); indices.Add(start + j); indices.Add(start + j + 1);
        }
    }
    public ArrayMesh Bake()
    {
        using var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = points.ToArray();
        data[(int)Mesh.ArrayType.Normal] = normals.ToArray();
        data[(int)Mesh.ArrayType.Color] = colors.ToArray();
        data[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        data[(int)Mesh.ArrayType.Index] = indices.ToArray();
        var result = new ArrayMesh();
        result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        result.SurfaceSetMaterial(0, StreetLight.Paint);
        return result;
    }
    public static MeshInstance3D Attach(Node3D parent, Mesh mesh, Vector3 pos = default, bool shadow = true)
    {
        var part = new MeshInstance3D
        {
            Mesh = mesh,
            Position = pos,
            CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.DoubleSided : GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(part); return part;
    }
    public void Box(float x, float y, float z, float w, float h, float d, int color, float yaw = 0, float top = 1.08f)
    {
        Vector3 center = new(x, y, z), u = new Vector3(Cos(yaw), 0, Sin(yaw)) * (w / 2), v = new Vector3(-Sin(yaw), 0, Cos(yaw)) * (d / 2), j = Vector3.Up * h;
        var a = center - u - v - j * .5f; var b = a + u * 2; var c = b + v * 2; var e = a + v * 2;
        Quad(a + j, e + j, c + j, b + j, color, top); Quad(a, b, c, e, color, .56f);
        Quad(a, b, b + j, a + j, color, .7f); Quad(b, c, c + j, b + j, color, .77f);
        Quad(c, e, e + j, c + j, color, .91f); Quad(e, a, a + j, e + j, color, .96f);
    }
    public void Rod(Vector3 a, Vector3 b, float r, float end, int color, int sides = 8, float depth = 1, float shade = 1)
    {
        Vector3 n = (b - a).Normalized(), right = Abs(n.Y) > .95f ? Vector3.Back.Cross(n).Normalized() : n.Cross(Vector3.Up).Normalized(), f = n.Cross(right).Normalized();
        Vector3 prev = right;
        for (int i = 1; i <= sides; i++)
        {
            var t = i * Tau / sides; var q = right * Cos(t) + f * (Sin(t) * depth);
            float k = .83f + .25f * ((prev + q).Normalized()).Dot(Sun);
            if (end > 0 && sides >= 8)
            {
                Vector3 na = prev.Normalized(), nb = q.Normalized();
                var slope = n * ((r - end) / Max(.001f, a.DistanceTo(b)));
                na = (na + slope).Normalized(); nb = (nb + slope).Normalized();
                Smooth(a + prev * r, a + q * r, b + q * end, b + prev * end,
                    na, nb, nb, na, color, (.62f + k * .4f) * shade);
            }
            else if (end > 0) Quad(a + prev * r, a + q * r, b + q * end, b + prev * end, color, k * shade);
            else Tri(a + prev * r, a + q * r, b, color, k * shade);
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

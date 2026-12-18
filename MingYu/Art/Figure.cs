using Godot;
using static System.MathF;

// Fight coordinates use XZ for the floor and Y for height.
static class Figure
{
    public static Vector3 W(Vector2 p, float h = 0) => new(p.X, h, p.Y);
    public static void Span(Node3D mesh, Vector3 a, Vector3 b, float width = 1)
    {
        Vector3 y = b - a; if (y.LengthSquared() < .000001f) y = Vector3.Up * .003f;
        Vector3 x = (Abs(y.Normalized().Dot(Vector3.Back)) < .94f ? y.Cross(Vector3.Back) : y.Cross(Vector3.Right)).Normalized();
        mesh.Transform = new Transform3D(new Basis(x * width, y, x.Cross(y).Normalized() * width), a);
    }
}

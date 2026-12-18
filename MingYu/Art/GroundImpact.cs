using Godot;
using static System.MathF;

// Draw the cracks on the paving under the feet. The two patterns are baked
// once, so even a rapid series of strikes doesn't rebuild meshes on contact.
sealed class GroundImpact
{
    readonly MeshInstance3D cracks, dust;
    readonly ArrayMesh regular = Pattern(9), charged = Pattern(13);
    readonly StandardMaterial3D cracksPaint = Paint(), dustPaint = Paint();
    double born;
    Notice hit;

    static StandardMaterial3D Paint() => new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        VertexColorUseAsAlbedo = true
    };

    public GroundImpact(Node3D parent)
    {
        cracks = Shapes.Attach(parent, regular, shadow: false);
        dust = Shapes.Attach(parent, Wave(), shadow: false);
        cracks.MaterialOverride = cracksPaint;
        dust.MaterialOverride = dustPaint;
        Clear();
    }

    static ArrayMesh Pattern(int count)
    {
        var m = new Shapes();
        void Split(Vector3 a, Vector3 b, float width)
        {
            var offset = (b - a).Cross(Vector3.Up).Normalized() * width;
            m.Quad(a - offset, a + offset, b + offset * .61f, b - offset * .61f, 0x111322);
            var seam = offset * .32f;
            m.Quad(a - seam, a + seam, b + seam * .28f, b - seam * .28f, 0xffb239);
        }
        for (int i = 0; i < count; i++)
        {
            var d = Vector2.FromAngle(i * Tau / count + .19f * Sin(41 * i));
            var last = Vector3.Zero;
            for (int j = 1; j <= 5; j++)
            {
                float reach = (.318f + .063f * (i * 7 % 4)) * j;
                var next = Figure.W(d.Rotated(.127f * Sin(j * 3.6f + i)) * reach);
                Split(last, next, .014f * (9 - j));
                if (j == 3 && i % 2 == 0) Split(next, Figure.W(d.Rotated(.39f) * (reach * 1.31f)), .056f);
                last = next;
            }
        }
        return m.Bake();
    }

    static ArrayMesh Wave()
    {
        var m = new Shapes();
        m.Band(0, 0, 0, .972f, .032f, 0xffe99d, 64);
        for (int i = 0; i < 8; i++)
        {
            float radius = 1.15f + .08f * Sin(i * 13);
            for (int j = 0; j < 5; j++)
            {
                float angle = i * PI * .25f + j * .093f;
                var a = Figure.W(Vector2.FromAngle(angle));
                var b = Figure.W(Vector2.FromAngle(angle + .093f));
                m.Quad(a * radius, b * radius, b * (radius + .049f), a * (radius + .049f), 0xf8b855);
            }
        }
        return m.Bake();
    }

    public void Clear() => cracks.Visible = dust.Visible = false;
    public void Strike(Notice n, double time)
    {
        hit = n; born = time;
        cracks.Mesh = n.Marked ? charged : regular;
        cracks.Position = Figure.W(n.At, .033f); dust.Position = Figure.W(n.At, .041f);
        cracks.Rotation = dust.Rotation = new(0, -n.To.Angle(), 0);
        cracks.Visible = dust.Visible = true;
    }

    public void Draw(double time)
    {
        if (!cracks.Visible) return;
        float age = (float)(time - born);
        if (age >= hit.Duration) { Clear(); return; }
        float spread = 1 - Pow(1 - Mathf.Clamp(age / .117f, 0, 1), 3);
        float scale = Max(.01f, spread * hit.Radius);
        cracks.Scale = new(scale, 1, scale);
        cracksPaint.AlbedoColor = new(1, 1, 1, 1 - age / hit.Duration);
        if (age >= .285f) { dust.Visible = false; return; }
        float f = age / .285f;
        float radius = (.41f + 1.97f * spread + .52f * f) * hit.Radius;
        dust.Scale = new(radius, 1, radius);
        dustPaint.AlbedoColor = new(1, 1, 1, 1 - f);
    }
}

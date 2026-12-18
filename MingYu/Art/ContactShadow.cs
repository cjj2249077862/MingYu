using Godot;
using static System.MathF;

// Soft ambient occlusion below the feet and static furniture. The long,
// directional shadow is cast separately by the actual geometry.
static class ContactShadow
{
    public static readonly ArrayMesh Mesh = Make();

    static ArrayMesh Make()
    {
        const int count = 24;
        using var builder = new SurfaceTool();
        builder.Begin(Godot.Mesh.PrimitiveType.Triangles);
        builder.SetMaterial(new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        });
        void Point(int i, float radius)
        {
            float t = i * Tau / count;
            builder.SetColor(new(.038f, .027f, .071f, .68f * Pow(1 - radius * radius, 2)));
            builder.AddVertex(new(.92f * radius * Cos(t), 0, .65f * radius * Sin(t)));
        }
        for (int step = 0; step < 4; step++)
            for (int i = 0; i < count; i++)
            {
                float r = step * .25f;
                Point(i, r); Point(i + 1, r + .25f); Point(i, r + .25f);
                if (step == 0) continue;
                Point(i, r); Point(i + 1, r); Point(i + 1, r + .25f);
            }
        return builder.Commit();
    }
}

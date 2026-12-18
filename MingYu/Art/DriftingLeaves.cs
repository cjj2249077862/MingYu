using Godot;
using static System.MathF;

// A few folded maple leaves in world space. They settle on the floor and
// stay put during hit stop. All leaves share one mesh and one draw call.
sealed class DriftingLeaves
{
    const int Count = 19;
    readonly MultiMesh leaves;
    readonly MultiMeshInstance3D batch;
    readonly Vector2[] seeds = new Vector2[Count];

    public DriftingLeaves(Node3D root)
    {
        var m = new Shapes();
        for (int j = -2; j <= 2; j++)
        {
            var edge = Vector2.FromAngle(j * .947f) * (1 - Abs(j) * .157f);
            var wing = edge.Orthogonal() * .264f;
            var mid = edge * .46f;
            m.Tri(Vector3.Zero, Figure.W(mid + wing, .141f), Figure.W(edge, .06f), 0xdf3822);
            m.Tri(Vector3.Zero, Figure.W(edge, .06f), Figure.W(mid - wing, .141f), 0xfc6927);
        }
        m.Tri(Vector3.Zero, new(-.88f, .029f, 0), new(0, 0, .083f), 0x8b3821);
        leaves = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            Mesh = m.Bake(),
            InstanceCount = Count
        };
        batch = new MultiMeshInstance3D
        {
            Multimesh = leaves,
            Name = "Maple",
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        root.AddChild(batch);
        for (int i = 0; i < Count; i++) seeds[i] = new(Sin(i * 12.4f + .42f), Cos(i * 5.733f + .4f));
    }

    public void Draw(Battlefield field, float clock)
    {
        bool visible = field.Site is Site.Crossroads or Site.LanternRow or Site.SealedCourt or Site.Bridgehead or Site.AgainstFlow;
        if (batch.Visible != visible) batch.Visible = visible;
        if (!visible) return;
        for (int j = 0; j < Count; j++)
        {
            float u = (clock * (.134f + .011f * (j % 4)) + j * .6180339f) % 1;
            float t = Min(1, u * 1.19f), phase = j * 2.63f + 14 * t;
            float height = .057f + (1 - t) * (5.64f + .44f * Cos(phase * .7f));
            float flutter = 1 - Mathf.SmoothStep(.82f, 1, t);
            float size = (.092f + .011f * (j % 6)) * Mathf.SmoothStep(0, .09f, u) * (1 - Mathf.SmoothStep(.915f, 1, u));
            var start = seeds[j] * new Vector2(field.X - 2.97f, field.Z - 1.33f);
            var p = start + new Vector2(-1.96f + 3.47f * t + .633f * Sin(phase), .642f * Cos(phase * .6f));
            var rotation = Basis.FromEuler(new(.64f * Sin(phase) * flutter, phase * .63f, 1.46f * Cos(phase * .74f) * flutter));
            leaves.SetInstanceTransform(j, new(rotation.Scaled(Vector3.One * Max(size, .0002f)), Figure.W(p, height)));
        }
    }
}

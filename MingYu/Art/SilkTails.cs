using Godot;
using static System.MathF;

// Continuous rolled strips. The knot follows the torso, while the free ends
// trail in the facing frame so they fan out as the torso twists into a hit.
sealed class SilkTails
{
    readonly ImmediateMesh mesh = new();
    const int Steps = 19;
    readonly Vector3[] fold = new Vector3[3 * (Steps + 1)];
    readonly Vector3[] normals = new Vector3[3 * (Steps + 1)];
    readonly Color[] dyes = new Color[3 * (Steps + 1)];
    float oldTime = -1, heading, surge, sweep;
    public void Reset() => oldTime = -1;
    public SilkTails(Node3D parent)
    {
        Shapes.Attach(parent, mesh);
    }

    public void Pose(Transform3D torso, Vector2 facing, float clock, float walk, float drive, AttackPose attack)
    {
        // The collar turns with the body. The outer end has a short delay,
        // continuous across footsteps and held on the world clock in hit stop.
        float yaw = facing.Angle();
        float dt = clock - oldTime;
        float follow = oldTime < 0 || dt < 0 ? 1 : 1 - Exp(-15 * dt);
        heading = Mathf.LerpAngle(heading, yaw, follow);
        surge = Mathf.Lerp(surge, walk * .32f + .56f * drive + .43f * attack.Jump + .24f * attack.Brace, follow);
        sweep = Mathf.Lerp(sweep, attack.Whip, follow);
        oldTime = clock;
        float bend = Mathf.Clamp(Mathf.AngleDifference(heading, yaw), -1.14f, 1.14f);
        mesh.ClearSurfaces();
        mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, StreetLight.Paint);
        mesh.SurfaceSetUV(new(-(int)Shapes.Surface.Silk, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            var knot = torso * new Vector3(-.297f, 1.458f, .062f * s);
            float length = 1.86f - .135f * s + .14f * walk + .22f * drive + .21f * attack.Push;
            Vector3 At(float t)
            {
                float ripple = Sin(4.85f * clock - 8.23f * t + .4f * s);
                float curl = Sin(3.47f * clock - 6.35f * t + 1.11f * s);
                var offset = new Vector3(-length * t,
                    t * (surge - .225f - s * .173f + .17f * ripple) + .146f * Sin(PI * t),
                    t * (.458f * s + .215f * curl - .451f * sweep));
                return knot + offset.Rotated(Vector3.Up, bend * t * t * .71f);
            }
            Vector3 Edge(float t, int edge)
            {
                float angle = -.91f * facing.X + .57f * Cos(4 * clock - 8 * t + .51f * s);
                float width = .124f + .034f * Sin(PI * t) - .092f * Pow(t, 5);
                float split = edge == 0 ? 0 : edge * .044f * Pow(t, 4) * s;
                return At(t + split) + new Vector3(0, width * edge * Sin(angle), width * edge * Cos(angle))
                    + (edge == 0 ? new Vector3(0, .039f, -.013f) : Vector3.Zero);
            }
            // Share tangents and dye across the seams. Each turn of the
            // cloth catches the light continuously, including in hit stop.
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                float light = .98f + .089f * Sin(t * 9.45f + clock * 4);
                for (int j = 0; j < 3; j++)
                {
                    fold[i * 3 + j] = Edge(t, j - 1);
                    dyes[i * 3 + j] = Shapes.C(j == 0 ? 0x87101a : j == 1 ? 0xf22214 : 0xff4b1b, light);
                }
            }
            for (int i = 0; i <= Steps; i++)
                for (int j = 0; j < 3; j++)
                {
                    int k = 3 * i + j;
                    var across = fold[j == 2 ? k : k + 1] - fold[j == 0 ? k : k - 1];
                    var along = fold[i == Steps ? k : k + 3] - fold[i == 0 ? k : k - 3];
                    normals[k] = across.Cross(along).Normalized();
                }
            for (int i = 0; i < Steps; i++)
                for (int j = 0; j < 2; j++)
                {
                    int k = i * 3 + j;
                    Emit(k); Emit(k + 1); Emit(k + 4);
                    Emit(k + 4); Emit(k + 3); Emit(k);
                }
        }
        mesh.SurfaceEnd();
    }

    void Emit(int index)
    {
        mesh.SurfaceSetNormal(normals[index]);
        mesh.SurfaceSetColor(dyes[index]);
        mesh.SurfaceAddVertex(fold[index]);
    }
}

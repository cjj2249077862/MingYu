using Godot;
using static System.MathF;

sealed class BronzeBell
{
    readonly MeshInstance3D bell, inlay;
    float currentSize = 1;
    readonly StandardMaterial3D heat = new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        VertexColorUseAsAlbedo = true
    };
    public Vector3 Center => bell.Position;
    readonly Node3D[] links = new Node3D[14];
    public BronzeBell(Node3D parent)
    {
        bell = Shapes.Attach(parent, BellFoundry.Cast());
        inlay = Shapes.Attach(bell, BellFoundry.Inlay(), shadow: false);
        inlay.Visible = false;
        var a = BellFoundry.Link(.28f);
        var b = BellFoundry.Link(.28f + PI / 2);
        for (int i=0; i<links.Length; i++) links[i] = Shapes.Attach(parent, (i&1)==0 ? a : b);
    }

    public void Place(Vector3 hand, Vector3 center, Vector2 dir, float tilt, bool energized, float tension,
        AttackPose motion, float age, float size)
    {
        inlay.Visible = energized || motion.Heat >= .56f;
        if (motion.Heat > 0)
        {
            float glow = motion.Heat * (.74f + .13f * Sin(age * 24));
            heat.AlbedoColor = new(1f, .79f, .39f, glow);
            bell.MaterialOverlay = heat;
        }
        else if (bell.MaterialOverlay != null) bell.MaterialOverlay = null;
        bell.Position = center; bell.Rotation = new(0, -Atan2(dir.Y, dir.X), tilt);
        if (currentSize != size)
        {
            bell.Scale = Vector3.One * size;
            currentSize = size;
        }
        var end = bell.Transform * new Vector3(0, .647f, 0);
        float slack = .21f * Max(0, 1.7f - hand.DistanceTo(end)) * (1 - tension);
        int count = Mathf.Clamp(Mathf.RoundToInt((hand.DistanceTo(end) + slack) / .212f), 2, links.Length);
        Vector3 a = hand, across = new(-dir.Y, 0, dir.X);
        for (int i = 0; i < links.Length; i++)
        {
            if (links[i].Visible != (i < count)) links[i].Visible = i < count;
            if (i >= count) continue;
            float t = (i + 1f) / count; var b = hand.Lerp(end, t) - Vector3.Up * (Sin(t * PI) * slack);
            if (i + 1 < count && (motion.Bow != 0 || motion.Vibration > 0))
            {
                float pulse = .052f * motion.Vibration * Sin(age * 103 - t * 9);
                b += (across * (motion.Bow + pulse) + Vector3.Up * pulse) * Sin(t * PI);
            }
            Figure.Span(links[i], a, b); a = b;
        }
    }
}

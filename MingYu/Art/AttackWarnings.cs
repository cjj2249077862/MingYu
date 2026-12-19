using Godot;
using System.Collections.Generic;

// The same plane is reused across attacks. Depth testing keeps the ink under
// the actors. Each active slot owns its uniforms so overlapping casts can
// change direction or enter the parry window independently.
sealed class AttackWarnings(Node3D parent)
{
    readonly Shader shader = GD.Load<Shader>("res://Art/Cinnabar.gdshader");
    readonly PlaneMesh plane = new() { Size = new(2, 2) };
    readonly List<(MeshInstance3D node, ShaderMaterial paint)> slots = new();
    int used;

    public const float Height = .054f;
    public static bool Active(Mob e) => e.Alive && !e.Lamp &&
        e.Intent is Intent.Wind or Intent.Strike && !(e.Attack == Strike.Rain && e.Mind != null);

    public static float Charge(Mob e) => Mathf.Clamp(1 - e.TimeToHit /
        Mathf.Max(.001f, e.Duration + (e.Guardable ? GuardState.Travel : 0)), 0, 1);

    public void Clear() => Trim(0);
    void Trim(int count)
    {
        while (used > count) slots[--used].node.Visible = false;
    }

    public void Draw(Battle battle)
    {
        int count = 0;
        foreach (var e in battle.Foes)
            if (Active(e)) count++;
        Trim(count);
        int index = 0;
        foreach (var e in battle.Foes)
        {
            if (!Active(e)) continue;
            if (index == slots.Count)
            {
                var material = new ShaderMaterial { Shader = shader, RenderPriority = 5 };
                var mesh = new MeshInstance3D { Mesh = plane, MaterialOverride = material,
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                parent.AddChild(mesh);
                slots.Add((mesh, material));
            }
            var (node, paint) = slots[index++];
            node.Visible = true;
            float r = e.Reach;
            var center = e.Linear ? e.Place + e.Aim * (.5f * r) : e.Place;
            node.Position = Figure.W(center, Height);
            node.Rotation = new(0, e.Guardable ? -e.Aim.Angle() : 0, 0);
            node.Scale = e.Linear ? new(.55f * r, 1, 1.55f * e.HalfWidth) : new(1.12f * r, 1, 1.12f * r);
            paint.SetShaderParameter("shape", e.Linear ? 1 : e.Guardable ? 0 : 2);
            paint.SetShaderParameter("span", e.HalfAngle);
            paint.SetShaderParameter("charge", Charge(e));
            paint.SetShaderParameter("parry", battle.ParryCue(e));
            paint.SetShaderParameter("power", e.Attack == Strike.Verdict ? 1.3f : e.Boss ? 1f : e.Elite ? .66f : .28f);
            paint.SetShaderParameter("reverse_cut", e.Attack == Strike.Follow);
            paint.SetShaderParameter("density", count >= 3 ? .66f : count == 2 ? .82f : 1f);
        }
        used = index;
    }
}

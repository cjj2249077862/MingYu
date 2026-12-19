using Godot;
using System.Collections.Generic;

static class AttackWarnings
{
    public const float Height = .054f;
    public static bool Active(Mob e) => e.Alive && !e.Lamp &&
        e.Intent is Intent.Wind or Intent.Strike && !(e.Attack == Strike.Rain && e.Mind != null);

    public static float Charge(Mob e) => Mathf.Clamp(1 - e.TimeToHit /
        Mathf.Max(.001f, e.Duration + (e.Guardable ? GuardState.Travel : 0)), 0, 1);
}

readonly record struct InkRelease(AttackMark Mark, double Start, float ContactHeight = 0)
{
    // The next warning starts just 60 ms into a linked cut. Lose the body
    // of that stroke early while its detached embers finish their flight.
    public float Duration => Mark.Attack switch
    {
        Strike.Quake => .48f,
        Strike.Hex => .34f,
        Strike.Verdict => .35f,
        Strike.Rush => .29f,
        _ when Mark.Linked => .17f,
        Strike.Cleave or Strike.Follow => .26f,
        _ => .21f
    };
    public float Phase(double now) => Mathf.Clamp((float)(now - Start) / Duration, 0, 1);
    public float StrokePhase(double now) => Mark.Linked
        ? Mathf.Clamp((float)(now - Start) / .105f, 0, 1) : Phase(now);
    public float Height(float phase) => Mathf.Lerp(ContactHeight, AttackWarnings.Height,
        Mathf.SmoothStep(.12f, 1, phase) * .68f);
}

// Both phases use the same local coordinates and depth test. Slots follow
// concurrent imprints, including overlapping releases and new warnings.
sealed class AttackInk(Node3D parent)
{
    readonly Shader shader = GD.Load<Shader>("res://Art/Cinnabar.gdshader");
    readonly PlaneMesh plane = new() { Size = new(2, 2) };
    readonly List<(MeshInstance3D node, ShaderMaterial paint)> slots = new();
    readonly List<InkRelease> releases = new();
    public IReadOnlyList<InkRelease> Releases => releases;
    int used;

    public void Release(AttackMark mark, double clock) => releases.Add(new(mark, clock));

    static float Power(AttackMark mark) => mark.Attack == Strike.Verdict ? 1.3f : mark.Source switch
    {
        Role.King => 1, Role.Elite or Role.Weaver => .66f, _ => .28f
    };

    static float ContactHeight(AttackMark mark, Battle battle, GuardCast guards)
    {
        if (mark.Floor) return AttackWarnings.Height;
        // Sample the socket only once, after the contact pose has been applied.
        // A skipped frame or an immediate stance break may hide that pose.
        foreach (var foe in battle.Foes)
            if (foe.Id == mark.Owner && foe.Attack == mark.Attack && foe.Intent == Intent.Impact &&
                guards?.Find(foe) is GuardRig actor)
                return Mathf.Clamp(actor.Tip.Y, .58f, 2.5f);
        return mark.Linear ? 1.6f : .8f + Power(mark) * .7f;
    }

    public void Clear()
    {
        releases.Clear();
        Trim(0);
    }
    void Trim(int count)
    {
        while (used > count) slots[--used].node.Visible = false;
    }

    public void Draw(Battle battle, GuardCast guards = null)
    {
        int count = 0;
        foreach (var e in battle.Foes)
            if (AttackWarnings.Active(e)) count++;
        float density = count >= 3 ? .66f : count == 2 ? .82f : 1f;
        int index = 0;
        foreach (var e in battle.Foes)
            if (AttackWarnings.Active(e))
                DrawMark(index++, new(e), AttackWarnings.Charge(e), battle.ParryCue(e), density, -1, AttackWarnings.Height);

        for (int i = releases.Count - 1; i >= 0; i--)
        {
            var hit = releases[i];
            if (hit.Phase(battle.WorldClock) >= 1 || hit.Start > battle.WorldClock) { releases.RemoveAt(i); continue; }
            float phase = hit.StrokePhase(battle.WorldClock);
            if (phase >= 1) continue;
            if (hit.ContactHeight == 0)
                releases[i] = hit = hit with { ContactHeight = ContactHeight(hit.Mark, battle, guards) };
            DrawMark(index++, hit.Mark, 1, false, density, phase, hit.Height(phase));
        }
        Trim(index);
        used = index;
    }

    void DrawMark(int index, AttackMark mark, float charge, bool parry, float density, float phase, float height)
    {
        if (index == slots.Count)
        {
            var material = new ShaderMaterial { Shader = shader, RenderPriority = 5 };
            var mesh = new MeshInstance3D { Mesh = plane, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            parent.AddChild(mesh);
            slots.Add((mesh, material));
        }
        var (node, paint) = slots[index];
        node.Visible = true;
        float r = mark.Reach;
        var center = mark.Linear ? mark.Place + mark.Aim * (.5f * r) : mark.Place;
        node.Position = Figure.W(center, height);
        node.Rotation = new(0, mark.Floor ? 0 : -mark.Aim.Angle(), 0);
        node.Scale = mark.Linear ? new(.55f * r, 1, 1.55f * mark.HalfWidth) : new(1.12f * r, 1, 1.12f * r);
        paint.SetShaderParameter("shape", mark.Linear ? 1 : mark.Floor ? 2 : 0);
        paint.SetShaderParameter("span", mark.HalfAngle);
        paint.SetShaderParameter("charge", charge);
        paint.SetShaderParameter("parry", parry);
        paint.SetShaderParameter("power", Power(mark));
        paint.SetShaderParameter("reverse_cut", mark.Attack == Strike.Follow);
        paint.SetShaderParameter("density", density);
        paint.SetShaderParameter("release_phase", phase);
    }
}

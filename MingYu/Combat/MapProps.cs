using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

sealed class BreakableState(BreakableSpec spec, int index)
{
    public readonly BreakableSpec Spec = spec;
    public readonly int Index = index;
    public readonly int MaxHealth = spec.Kind == BreakableKind.Crate ? 120 : 80;
    public int Health = spec.Kind == BreakableKind.Crate ? 120 : 80;
    public float Flash;
    public bool Alive => Health > 0;
    public Vector2 Pos => Spec.Pos;
    public float Radius => Spec.Kind == BreakableKind.Crate ? .62f : .52f;
}

sealed partial class Battle
{
    public const float BodyRadius = .42f;
    public readonly List<BreakableState> Breakables = new();

    void ResetBreakables()
    {
        Breakables.Clear();
        var plan = Field.Expanded ? Field.Plan : null;
        if (plan != null)
        {
            for (int i = 0; i < plan.Breakables.Length; i++)
                Breakables.Add(new BreakableState(plan.Breakables[i], i));
        }
        navDirty = guideDirty = true;
    }

    bool BlockedByBreakable(Vector2 p, float radius)
    {
        for (int i = 0; i < Breakables.Count; i++)
        {
            var b = Breakables[i];
            if (!b.Alive) continue;
            float reach = radius + b.Radius;
            if (p.DistanceSquaredTo(b.Pos) < reach * reach) return true;
        }
        return false;
    }

    public bool FreePosition(Vector2 p, float radius) => Field.Free(p, radius) && !BlockedByBreakable(p, radius);

    public Vector2 CastReach(Vector2 from, Vector2 delta, float radius)
    {
        if (!Field.Expanded) return Bounds(from + delta);
        int steps = Math.Max(1, (int)Ceiling(delta.Length() / .2f));
        Vector2 at = from;
        for (int i = 1; i <= steps; i++)
        {
            var next = from + delta * (i / (float)steps);
            if (!FreePosition(next, radius)) break;
            at = next;
        }
        return at;
    }

    // Axis-separated sliding against the union boundary, walls, pillars and
    // intact breakables. Deltas are small enough (max dash ~0.3m per tick)
    // that no solid is thinner than the sweep, so no tunneling is possible.
    public Vector2 MoveBody(Vector2 from, Vector2 delta, float radius)
    {
        if (!Field.Expanded) return Bounds(from + delta);
        if (delta.LengthSquared() < .0000001f) return from;
        var full = from + delta;
        if (FreePosition(full, radius)) return full;
        var x = new Vector2(delta.X, 0);
        var y = new Vector2(0, delta.Y);
        bool xok = Abs(delta.X) > .00001f && FreePosition(from + x, radius);
        bool yok = Abs(delta.Y) > .00001f && FreePosition(from + y, radius);
        if (xok && yok) return Abs(delta.X) >= Abs(delta.Y) ? from + x : from + y;
        if (xok) return from + x;
        if (yok) return from + y;
        return from;
    }

    void HitPropsCircle(Vector2 center, float radius, int damage)
    {
        for (int i = 0; i < Breakables.Count; i++)
        {
            var prop = Breakables[i];
            if (!prop.Alive || center.DistanceTo(prop.Pos) > radius + prop.Radius) continue;
            HitBreakable(prop, damage, prop.Pos - center);
        }
    }

    void HitBreakable(BreakableState prop, int damage, Vector2 direction)
    {
        if (!prop.Alive) return;
        prop.Health = Math.Max(0, prop.Health - damage);
        prop.Flash = .16f;
        int wood = prop.Spec.Kind == BreakableKind.Crate ? 0xc68a4e : 0xb57942;
        if (prop.Alive)
        {
            Fx(Effect.Smash, prop.Pos, .42f, .23f, wood, "", Dir(direction, Vector2.Down));
            return;
        }
        navDirty = guideDirty = true;
        Fx(Effect.Smash, prop.Pos, 1.55f, .54f, wood, "", Dir(direction, Vector2.Down));
        Fx(Effect.Ring, prop.Pos, 1.25f, .34f, 0xffc46b);
        SoundAt(Sound.Crack);
        Shake?.Invoke(.065f);
    }

    void TickProps(float dt)
    {
        for (int i = 0; i < Breakables.Count; i++)
            if (Breakables[i].Flash > 0) Breakables[i].Flash = Max(0, Breakables[i].Flash - dt);
    }
}

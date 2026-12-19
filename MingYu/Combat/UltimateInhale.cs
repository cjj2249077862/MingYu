using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;

sealed partial class Battle
{
    // 万鬼归寂 now owns the old 锁魂 pull: light enemies inside the final
    // blast radius are drawn toward the bell during its wind-up. Tough foes
    // are never moved or staggered by the inhale. It deals no damage, energy
    // or stance damage; those still come only from the released shockwave.
    readonly HashSet<int> inhaled = new();
    readonly Dictionary<int, float> inhaleAngles = new();
    bool inhalePlanned;
    float inhaleRadius = 1.52f;
    public bool IsInhaled(Mob e) => inhaled.Contains(e.Id);
    public static float UltimateRadius(Fighter h) => 7f * (h.Has(Gift.Wide) ? 1.25f : 1);
    public float InhaleRing(Mob e) => inhaleRadius;
    bool Inhaling(Mob e) => Player.Action == Move.Ultimate && !Player.Connected && inhaled.Contains(e.Id);

    void BeginUltimate()
    {
        inhaled.Clear(); inhaleAngles.Clear(); inhalePlanned = false;
        var h = Player;
        if (h.Has(Gift.Magnet))
            pulses.Add(new(h.Impact, UltimateRadius(h), .08f, 0, 90, WaveKind.Magnet));
    }

    // Capture the whole light group once. Their destination slots are evenly
    // fanned around the hero, centred on the side they came from. That lets
    // a pack from one direction curl into a tight ring instead of piling on
    // one point or being pushed back out by body separation.
    void PlanInhale()
    {
        inhalePlanned = true;
        var h = Player;
        float reach = UltimateRadius(h);
        var group = new List<(Mob foe, float angle)>();
        Vector2 mean = Vector2.Zero;
        foreach (var e in Foes)
        {
            if (!e.Alive || !e.Light || e.SpawnTime > 0) continue;
            Vector2 delta = e.Pos - h.Pos;
            if (delta.Length() > reach) continue;
            float angle = Atan2(delta.Y, delta.X);
            group.Add((e, angle));
            inhaled.Add(e.Id);
            if (delta.LengthSquared() > .0001f) mean += delta.Normalized();
        }
        if (group.Count == 0) return;
        float centre = mean.LengthSquared() > .0025f ? mean.Angle() : h.Locked.Angle();
        // A dozen blades need roughly 1.2m between adjacent centres or their
        // shoulders and blades bury the hero. Three or fewer keep the tight
        // 1.52m ring; larger packs form a wider clear ring around the bell.
        inhaleRadius = Max(1.52f, group.Count * 1.22f / Tau);
        group.Sort((a, b) => MathF.IEEERemainder(a.angle - centre, Tau)
            .CompareTo(MathF.IEEERemainder(b.angle - centre, Tau)));
        for (int i = 0; i < group.Count; i++)
            inhaleAngles[group[i].foe.Id] = centre + ((i + .5f) / group.Count - .5f) * Tau;
    }

    void GatherInhale(float dt)
    {
        var h = Player;
        if (dt <= 0 || h.Connected || h.Age >= Fighter.UltimateTime) return;
        if (!inhalePlanned) PlanInhale();
        float t = System.Math.Clamp(h.Age / Fighter.UltimateTime, 0f, 1f);
        // Start as a gentle tug, then accelerate sharply into the release.
        // Even a target on the far edge of a widened blast reaches its slot
        // before the bell opens.
        float travel = (3f + 95f * Pow(t, 1.8f)) * dt;
        foreach (var e in Foes)
        {
            if (!e.Alive || !inhaleAngles.TryGetValue(e.Id, out float angle) || !e.Light) continue;
            e.Kick = Vector2.Zero;
            e.Intent = Intent.Track;
            e.Stagger = Max(e.Stagger, .36f);
            Vector2 goal = h.Pos + Vector2.FromAngle(angle) * inhaleRadius;
            Vector2 delta = goal - e.Pos;
            float distance = delta.Length();
            if (distance > .001f)
                e.Pos = MoveBody(e.Pos, delta / distance * Min(distance, travel), e.Radius);
        }
    }
}

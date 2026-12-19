using Godot;
using System;
using static System.MathF;

// Aim, warning polygons and the world use a single orthographic projection.
// Follow is sampled at the same rate as movement. Hit stop and pause freeze
// the base frame. Impulse, tremor and counter zoom are applied independently.
sealed class FollowCamera
{
    // Release 0.2 lifts the view a few degrees and pulls back about 6%, keeping
    // silhouettes, gate arrows and telegraphs legible across the larger halls.
    public const float Pitch = 54f * PI / 180f, Width = 29.6f;
    public const float TemplePitch = 48f * PI / 180f;
    static readonly Vector2 Home = new(0, -.48f);
    public Vector2 Center { get; private set; } = Home;
    // Keep the simulation's awareness rectangle independent from the shot.
    // The same combat replay must still produce the same attacks and damage.
    public Vector2 Shot { get; private set; } = Home;
    bool templeEntered;
    static float NorthLimit(Site site) => site switch
    {
        Site.Crossroads => -5.23f, Site.LanternRow => -3.94f, Site.SealedCourt => -4.79f,
        Site.Bridgehead => -6.45f, Site.AgainstFlow => -4.88f, Site.Causeway => -6.42f,
        Site.Playhouse => -2.76f, Site.SpiritMarket => -3.13f, Site.Stairway => -9.2f,
        _ => Home.Y
    };
    public void Reset(Battlefield field)
    {
        Center = Home;
        templeEntered = false;
        if (field.Site == Site.OldTemple) { Shot = TempleFrame.Drill; return; }
        if (field.Expanded) { Shot = Home; return; }
        Shot = new(0, Max(field.Site == Site.Stairway ? -3.56f : -4.24f, NorthLimit(field.Site)));
    }

    static float FollowAxis(float p, float slack, float limit)
    {
        float d = Max(0, Abs(p) - slack);
        // Ease into and out of tracking, including at a rail. A small step
        // during a combo should not drag the floor underneath the player.
        const float ease = 1.4f;
        if (d < ease) d = d * d / (2 * ease);
        else d -= ease / 2;
        if (d > limit - ease / 2)
        {
            float left = Max(0, limit + ease / 2 - d);
            d = limit - left * left / (2 * ease);
        }
        return CopySign(d, p);
    }

    public void Track(Battlefield field, Vector2 focus, float dt,
        System.Collections.Generic.IReadOnlyList<Mob> enemies = null)
    {
        if (field.Fixed || dt <= 0) return;
        if (field.Expanded)
        {
            var plan = field.Plan;
            float midX = plan.Center.X, midY = plan.Center.Y;
            float limitX = Max(0, plan.Width * .5f - 8.75f), limitY = Max(0, plan.Depth * .5f - 5.05f);
            Vector2 goal = new(
                midX + FollowAxis(focus.X - midX, 1.55f, limitX),
                midY + FollowAxis(focus.Y - midY, 1.45f, limitY) + Home.Y);
            Center = Center.Lerp(goal, 1 - Exp(-10.6f * dt));
            if (Center.DistanceSquaredTo(goal) < .000001f) Center = goal;
            if (field.Site == Site.Sanctuary && enemies != null)
            {
                foreach (var e in enemies)
                {
                    if (!e.Boss || !e.Alive) continue;
                    Shot = TempleFrame.Focus(Center, Shot, focus, e.Pos, dt);
                    return;
                }
            }
            Shot = Center;
            return;
        }
        Vector2 target = new(FollowAxis(focus.X, 1.55f, field.X - 8.75f),
            FollowAxis(focus.Y, 1.45f, field.Z - 5.05f) + Home.Y);
        Center = Center.Lerp(target, 1 - Exp(-10.6f * dt));
        if (Center.DistanceSquaredTo(target) < .000001f) Center = target;
        if (field.Site == Site.Sanctuary && enemies != null)
        {
            foreach (var e in enemies)
            {
                if (!e.Boss || !e.Alive) continue;
                templeEntered = true;
                Shot = TempleFrame.Focus(Center, Shot, focus, e.Pos, dt);
                return;
            }
            // Allow the normal approach, then hold the shot on the final fall.
            if (!templeEntered) Shot = Center;
            return;
        }
        float line = NorthLimit(field.Site);
        if (line == Home.Y) { Shot = Center; return; }
        // Frame the facades at entry. Ease back to normal as the fight
        // moves south. Leave room below any threat in the original view.
        float wanted = Min(target.Y, Max(line, focus.Y - 5.36f + 2.2f * Mathf.SmoothStep(1.2f, 5, focus.Y)));
        float safety = focus.Y - 5.58f, frame = wanted;
        if (enemies != null)
        {
            foreach (var enemy in enemies)
            {
                // Prepare for an approach before a southern or side attacker
                // crosses the AI rectangle. A spawn must not snap the shot.
                var d = enemy.Pos - Center;
                if (!enemy.Alive || d.Y <= 0 || d.Y >= 10.7f || Abs(d.X) >= 14) continue;
                float weight = (1 - Mathf.SmoothStep(7.9f,10.7f,d.Y)) *
                    (1 - Mathf.SmoothStep(11.75f,14,Abs(d.X)));
                float goal = Min(target.Y, enemy.Pos.Y - 7.84f);
                frame = Max(frame, Mathf.Lerp(wanted, goal, weight));
                if (enemy.Intent is Intent.Wind or Intent.Strike && InCombatView(enemy.Pos))
                    safety = Max(safety, enemy.Pos.Y - 8.3f);
            }
        }
        float newY = Mathf.Lerp(Shot.Y, Max(frame, safety), 1 - Exp(-10.6f * dt));
        float y = Mathf.MoveToward(Shot.Y, newY, 12.8f * dt);
        Shot = new(Center.X, Min(Center.Y, Max(y, safety)));
    }

    // Reserve room for HUD, enemy silhouette, tremor and maximum parry zoom.
    public bool InCombatView(Vector2 position)
    {
        var relative = position - Center;
        return Abs(relative.X) <= 11.75f && relative.Y >= -5.9f && relative.Y <= 7.9f;
    }

    public static Vector2 Project(Vector2 ground, float height, Vector2 center, float scale, float pitch = Pitch) =>
        new(800 + (ground.X - center.X) * scale, 450 + ((ground.Y - center.Y) * Sin(pitch) - height * Cos(pitch)) * scale);
    public static Vector2 Ground(Vector2 pixel, Vector2 center, float scale, float pitch = Pitch) =>
        center + new Vector2((pixel.X - 800) / scale, (pixel.Y - 450) / scale / Sin(pitch));
}

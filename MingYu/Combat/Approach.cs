using Godot;
using static System.MathF;

sealed partial class Battle
{
    double nextMelee;
    // Duels and the repeatable weapon demos keep their original choreography.
    public bool Tactics => Stage != Rooms.Finale && !ScriptedDrill && !TrialOpening;

    void Walk(Mob e, Vector2 direction, float speed, float dt, bool seek = false)
    {
        e.Moving = true;
        e.Walk += dt;
        if (Field.Expanded && seek) direction = SeekDirection(e, Player.Pos, direction);
        e.Pos = MoveBody(e.Pos, direction * dt * speed, e.Radius);
    }

    // Only uncommitted enemies can reposition. Once a telegraph starts,
    // the normal windup, lock, contact, parry and recovery own the move.
    bool Approach(Mob e, Vector2 d, float distance, float reach, float dt)
    {
        float speed = e.Boss ? 2.95f : e.Light ? 2.31f : 1.94f;
        if (e.Kind == Role.Blade) speed += .19f * (e.Id % 4);
        if (e.Bound) speed *= 1.28f;
        if (!Tactics)
        {
            if (distance <= reach) return false;
            Walk(e, d, speed, dt, seek: true);
            return true;
        }

        Dec(ref e.FootworkCooldown, dt);
        float side = ((e.Id + e.Sequence) & 1) == 0 ? 1 : -1;
        bool visible = Camera.InCombatView(e.Pos);
        bool caster = e.Kind == Role.Caster;
        if (!visible)
        {
            // Do not open a spear line or place a seal from outside the shot.
            e.Sidestep = 0;
            Walk(e, d, distance > 8 ? 4.84f : speed, dt, seek: true);
            return true;
        }
        if (e.FootworkCooldown <= 0 && (caster && distance < 4.3f || e.Kind == Role.Pike && distance < 1.83f))
        {
            // One short retreat, then commit even when cornered. Never kite
            // indefinitely or take the player on a chase around the arena.
            var retreat = (-d + d.Orthogonal() * (.46f * side)).Normalized();
            float step = caster ? 1.87f : .84f;
            var goal = Bounds(e.Pos + retreat * step);
            if (goal.DistanceSquaredTo(e.Pos) < .25f || !Camera.InCombatView(goal))
                goal = Bounds(e.Pos + d.Orthogonal() * (step * side));
            e.Footwork = Dir(goal - e.Pos, -d);
            e.Sidestep = Min(step, goal.DistanceTo(e.Pos)) / 3.42f;
            e.FootworkCooldown = caster ? 3.4f : 2.1f;
        }
        if (e.Sidestep > 0)
        {
            Walk(e, e.Footwork, 3.42f, Min(dt, e.Sidestep));
            Dec(ref e.Sidestep, dt);
            return true;
        }
        if (distance <= reach)
        {
            // Waiting blades occupy a flank instead of piling into the
            // body of the attacker. Advance again as soon as a slot opens.
            if (e.Kind == Role.Blade && WorldClock < nextMelee && distance > .91f)
                Walk(e, d.Orthogonal() * side, 1.24f, dt);
            return false;
        }
        if (e.Kind == Role.Blade && Stage > 1 && distance is > 1.9f and < 7.9f && Foes.Count > 2 && e.Id % 3 != 0)
        {
            // Steer toward the open shoulder. Fixed left/right assignment
            // would send some adjacent blades through one another.
            float crowd = 0;
            foreach (var other in Foes)
            {
                if (other == e || !other.Alive) continue;
                var offset = other.Pos - e.Pos;
                float gap = offset.LengthSquared();
                if (gap < 15) crowd += d.Cross(offset) * (1 - gap / 15) / Max(.6f, gap);
            }
            float arc = .67f * Mathf.SmoothStep(1.9f, 3.8f, distance);
            var flank = d.Rotated(-Mathf.Clamp(crowd * 2.3f, -1, 1) * arc);
            if (Field.Expanded ? FreePosition(e.Pos + flank, e.Radius * .62f) : Bounds(e.Pos + flank) == e.Pos + flank) d = flank;
        }
        if (e.Elite)
        {
            speed = 2.61f;
            if (distance < 6.8f) d = d.Rotated(.34f * side);
        }
        // Compress long approaches only. The last few metres retain the
        // slower approach so there is room to set up a sweep or heavy hit.
        speed = Mathf.Lerp(speed, 4.68f, Mathf.SmoothStep(5.1f, 12.3f, distance));
        Walk(e, d, speed, dt, seek: true);
        return true;
    }
}

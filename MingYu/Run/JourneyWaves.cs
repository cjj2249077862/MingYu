using Godot;
using System;

// Room progression is measured along the entry-to-exit axis. Walking past a
// bend counts even when the player cuts across the courtyard or takes a flank.
sealed partial class Battle
{
    public Vector2 JourneyNextStation =>
        !InExpedition ? Vector2.Zero : JourneyRoom.Layout.Stations[Math.Min(Wave, groups.Length - 1)].Center;

    void PlanJourneyRoom(ExpeditionRoom room)
    {
        if (room.Kind == ExpeditionRoomKind.Boss)
        {
            Doors.Add((room.Layout.BossPoint, Role.King));
            SpawnIn = .62f;
            return;
        }
        PlanJourneyWave();
        SpawnIn = .5f;
    }

    void ScheduleJourney()
    {
        if (Doors.Count > 0 || Wave == 0 || Wave >= groups.Length) return;
        // Keep the next group out of the current swing until the player has
        // advanced. A quick clear gets a longer approach window, so the next
        // group closes part of the gap. The last wave stays beside the doors.
        int left = Foes.Count;
        if (left > 5) return;
        var path = JourneyRoom.Layout;
        float progress = path.Progress(Player.Pos);
        if (Wave == 1 && progress < 2.4f) return;
        float lead = path.Progress(JourneyNextStation) - progress;
        bool last = Wave == groups.Length - 1;
        float window = left == 0 ? 19.5f : 12.6f;
        if (last) window = left == 0 ? 12f : 9f;
        if (lead > window) return;
        if (last && lead > 0 && Player.Pos.DistanceTo(JourneyNextStation) > window + .8f) return;
        if (left > 0 && progress < path.Progress(path.Stations[Wave - 1].Center) - 5.2f) return;
        PlanJourneyWave();
        SpawnIn = left == 0 ? .38f : .5f;
    }

    // Lay down a staggered front and a deeper line. A flank is an authored
    // part of this wave, never a second objective or a compulsory detour.
    void PlanJourneyWave()
    {
        var path = JourneyRoom.Layout;
        var post = path.Stations[Wave];
        Vector2 forward = path.Forward, side = forward.Orthogonal();
        var roles = groups[Wave];
        bool passed = (post.Center - Player.Pos).Dot(forward) < 2;
        Vector2 front = passed ? Player.Pos + forward * 5.6f : post.Center;
        bool split = !passed && post.Wing is Vector2 wing && (wing - Player.Pos).Dot(forward) > 1.6f;
        int rank = 0, guard = 0;
        for (int i = 0; i < roles.Length; i++)
        {
            Role role = roles[i];
            bool detached = split && (i == 1 || i == 3 && roles.Length >= 5);
            bool rear = role is Role.Caster or Role.Pike;
            Vector2 q;
            if (detached)
                q = post.Wing.Value + (i == 1 ? Vector2.Zero : side * 1.4f);
            else
            {
                int n = rear ? guard++ : rank++;
                float offset = n == 0 ? 0 : (n % 2 == 0 ? -1 : 1) * ((n + 1) / 2) * 1.42f;
                float depth = rear ? 1.76f : Math.Abs(offset) * .16f;
                q = front + side * offset + forward * depth;
                // Leave the back rank at its post. After a one-hit clear a
                // single leading blade meets the hero on the long approach.
                if (i == 0 && Wave > 0 && !passed && role == Role.Blade && Foes.Count == 0)
                {
                    var gap = q - Player.Pos;
                    // Hold the approach to the far gate together so that
                    // the player clears the previous line close to the exit.
                    float reach = Wave == groups.Length - 2 ? 9.5f : 6.5f;
                    if (gap.Length() > reach)
                        q -= gap.Normalized() * Math.Min(11.5f, gap.Length() - reach);
                }
            }
            Doors.Add((OpenSlot(q, forward), role));
        }
    }

    // Search alternately to the right and left, beginning straight ahead.
    static Vector2 Fan(Vector2 forward, int k, int count) =>
        forward.Rotated((k % 2 == 0 ? -1 : 1) * ((k + 1) / 2) * MathF.Tau / count);

    Vector2 OpenSlot(Vector2 intended, Vector2 forward)
    {
        bool Clear(Vector2 q, bool ahead)
        {
            Vector2 delta = q - Player.Pos;
            if (delta.LengthSquared() < 2.15f * 2.15f || ahead && delta.Dot(forward) < .85f) return false;
            if (!FreePosition(q, .61f)) return false;
            foreach (var door in Doors)
                if (door.point.DistanceSquaredTo(q) < 1.22f * 1.22f) return false;
            foreach (var mob in Foes)
                if (mob.Alive && mob.Pos.DistanceSquaredTo(q) < 1.22f * 1.22f) return false;
            return true;
        }

        if (Clear(intended, true)) return intended;
        // Move a crowded mark locally, trying forward and sideways first.
        for (int ring = 1; ring <= 4; ring++)
            for (int k = 0; k < 12; k++)
            {
                Vector2 q = intended + Fan(forward, k, 12) * (ring * 1.3f);
                if (Clear(q, true)) return q;
            }
        // A sprint all the way to a boundary can exhaust forward space.
        // In that case telegraph across the open flank, never inside a body.
        for (int pass = 0; pass < 2; pass++)
            for (int r = 0; r < 6; r++)
                for (int k = 0; k < 24; k++)
                {
                    Vector2 q = Player.Pos + Fan(forward, k, 24) * (4.5f + r * 1.3f);
                    if (Clear(q, pass == 0)) return q;
                }
        throw new InvalidOperationException($"No clear formation slot at {Player.Pos} on {Field.Site}");
    }

    void RefreshJourneyEntries()
    {
        if (JourneyRoom.Kind == ExpeditionRoomKind.Boss || Doors.Count == 0) return;
        var forward = JourneyRoom.Layout.Forward;
        // A dash may cross the warning line. Reposition the formation before
        // it materialises so that a shortcut still leads to a visible fight.
        foreach (var door in Doors)
        {
            var delta = door.point - Player.Pos;
            if (delta.Dot(forward) >= .55f && delta.LengthSquared() >= 1.9f * 1.9f) continue;
            Doors.Clear();
            PlanJourneyWave();
            return;
        }
    }
}

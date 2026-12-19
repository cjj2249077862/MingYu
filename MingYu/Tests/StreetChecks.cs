using Godot;
using System;
using System.Linq;

static class StreetChecks
{
    static bool Props(Battle battle)
    {
        var plan = battle.Field.Plan;
        var old = WorldMaps.Get(plan.Site);
        bool valid = plan.Walls.Length >= old.Walls.Length + 6 && plan.Breakables.Length >= old.Breakables.Length + 8;
        for (int i = old.Walls.Length; i < plan.Walls.Length; i++)
        {
            var w = plan.Walls[i];
            var footprint = new MapRect(w.Name, w.X0, w.Y0, w.X1, w.Y1);
            bool ok = !battle.FreePosition(w.Center, Battle.BodyRadius);
            foreach (float x in new[] { w.X0, w.X1 })
                foreach (float y in new[] { w.Y0, w.Y1 }) ok &= plan.Contains(new(x, y));
            ok &= plan.Pillars.All(p => !plan.CircleHitsRect(p.Pos, p.Radius, footprint));
            for (int j = 0; j < i; j++)
            {
                var u = plan.Walls[j];
                ok &= !footprint.Overlaps(new(u.Name, u.X0, u.Y0, u.X1, u.Y1));
            }
            if (!ok) GD.PrintErr($"STREET fixture overlap {plan.Site} {w.Name} {w.Center}");
            valid &= ok;
        }
        foreach (var prop in battle.Breakables)
        {
            bool ok = plan.Free(prop.Pos, prop.Radius) &&
                battle.Breakables.All(other => other == prop || other.Pos.DistanceTo(prop.Pos) >= other.Radius + prop.Radius + .07f);
            if (!ok) GD.PrintErr($"STREET prop overlap {plan.Site} {prop.Pos}");
            valid &= ok;
        }
        return valid;
    }

    // Try the very same direction used by the between-pack chevrons with
    // every crate still standing. Include the pillar-edge regression point.
    static bool Walk(Battle b, Vector2 from, Vector2 goal)
    {
        for (int i = 0; i < 480; i++)
        {
            if (from.DistanceSquaredTo(goal) < .5f * .5f) return true;
            var direction = b.Guide(from, goal, (goal - from).Normalized());
            from = b.MoveBody(from, direction * (5.88f / 60), Battle.BodyRadius);
        }
        GD.PrintErr($"STREET walk stuck {b.Field.Site} {from} => {goal}");
        return false;
    }

    public static void Run(Action<bool, string> expect)
    {
        bool props = true, guided = true, flanks = true, formations = true;
        var rooms = PaceChecks.Samples();
        foreach (var room in rooms)
        {
            var b = new Battle(31); b.BeginRoom(room);
            var layout = room.Layout;
            if (room.Kind == ExpeditionRoomKind.Normal)
            {
                props &= Props(b);
                MapChecks.Flood(b, layout.Entry);
            }
            var start = layout.Entry;
            foreach (var station in layout.Stations)
            {
                guided &= Walk(b, start, station.Center);
                start = station.Center;
            }
            foreach (var gate in layout.Gates) guided &= Walk(b, start, gate);
            if (room.Site == Site.Stairway && room.Kind == ExpeditionRoomKind.Elite)
                guided &= Walk(b, new(18.998661f, 14.929925f), layout.Stations[2].Center);
            flanks &= layout.Stations.Any(s => s.Wing.HasValue) &&
                layout.Stations.Any(s => Math.Abs(s.Center.X) >= 12 || s.Wing is Vector2 wing && Math.Abs(wing.X) >= 12);
            // Dash through a marked approach, leaving the real planner to
            // refit the slots without putting an enemy on top of the player.
            b.Player.Pos = layout.Stations[0].Center;
            for (int f = 0; f < 60 && b.Wave == 0; f++)
                b.Step(1 / 60f, new(layout.Forward, b.JourneyNextStation, Dodge: f == 0));
            var log = b.JourneySpawnLog;
            formations &= log.Count == room.Groups[0].Length && log.All(e =>
                b.FreePosition(e.at, .59f) && e.at.DistanceTo(e.hero) >= 1.89f &&
                (e.at - e.hero).Dot(layout.Forward) > .25f &&
                log.Count(q => q.at.DistanceTo(e.at) < 1.2f) == 1);
        }
        expect(props, "streets: collision matches interior fixtures, clear cargo and connected floors on ten maps");
        expect(guided, "streets: walk all normal/elite bends and each exit with props intact, including the stair pillar");
        expect(flanks && rooms.Length == 20 && rooms.GroupBy(r => r.Site).All(g => g.Select(r => r.Layout.Entry).Distinct().Count() == 2),
            "streets: different entries and side formations for all twenty routes");
        expect(formations, "streets: rushing the first telegraph keeps spawns ahead, distinct and clear of live obstacles");
    }
}

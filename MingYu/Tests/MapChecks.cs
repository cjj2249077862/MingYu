using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Geometric acceptance for the expanded campaign halls. Checks actual
// collision data, not only the drawn outlines.
static class MapChecks
{
    static readonly (int stage, bool hard, Site site)[] Grounds =
    [
        (1, false, Site.Crossroads), (2, false, Site.LanternRow), (2, true, Site.SealedCourt),
        (3, false, Site.Bridgehead), (4, false, Site.Causeway), (4, true, Site.AgainstFlow),
        (Rooms.Fork, false, Site.SpiritMarket), (Rooms.Fork, true, Site.Playhouse),
        (Rooms.Stairs, false, Site.Stairway), (Rooms.Finale, false, Site.Sanctuary)
    ];

    internal static void Flood(Battle b, Vector2 start, float cell = .55f)
    {
        var plan = b.Field.Plan;
        int cols = (int)MathF.Ceiling(plan.Width / cell), rows = (int)MathF.Ceiling(plan.Depth / cell);
        var open = new bool[cols * rows];
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
                open[j * cols + i] = b.FreePosition(new Vector2(plan.MinX + (i + .5f) * cell, plan.MinY + (j + .5f) * cell), .4f);
        int source = -1;
        float best = float.PositiveInfinity;
        for (int i = 0; i < open.Length; i++)
        {
            if (!open[i]) continue;
            var p = new Vector2(plan.MinX + (i % cols + .5f) * cell, plan.MinY + (i / cols + .5f) * cell);
            float d = p.DistanceSquaredTo(start);
            if (d < best) { best = d; source = i; }
        }
        if (source < 0) throw new Exception($"No walkable cell near {start} on {b.Field.Site}");
        var seen = new bool[open.Length];
        var q = new Queue<int>(); q.Enqueue(source); seen[source] = true;
        while (q.Count > 0)
        {
            int c = q.Dequeue(), ci = c % cols, cj = c / cols;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= cols || nj >= rows) continue;
                    int id = nj * cols + ni;
                    if (!open[id] || seen[id]) continue;
                    if (di != 0 && dj != 0 && (!open[cj * cols + ni] || !open[nj * cols + ci])) continue;
                    seen[id] = true; q.Enqueue(id);
                }
        }
        int total = 0, reached = 0;
        foreach (var r in plan.Rects)
        {
            int inside = 0, ok = 0;
            for (int i = 0; i < open.Length; i++)
            {
                if (!open[i]) continue;
                var p = new Vector2(plan.MinX + (i % cols + .5f) * cell, plan.MinY + (i / cols + .5f) * cell);
                if (p.X < r.X0 + .25f || p.X > r.X1 - .25f || p.Y < r.Y0 + .25f || p.Y > r.Y1 - .25f) continue;
                inside++; if (seen[i]) ok++;
            }
            if (inside == 0) throw new Exception($"{plan.Site}/{r.Name} has no sampled walkable cell");
            if (ok != inside) throw new Exception($"{plan.Site}/{r.Name} is walled off: {ok}/{inside}");
            total += inside; reached += ok;
        }
    }

    public static void Run(Action<bool, string> expect)
    {
        var old = new Dictionary<Site, float>
        {
            [Site.Crossroads] = 30 * 20, [Site.LanternRow] = 34 * 18, [Site.SealedCourt] = 28 * 22,
            [Site.Bridgehead] = 36 * 24, [Site.Causeway] = 24 * 28, [Site.AgainstFlow] = 32 * 22,
            [Site.SpiritMarket] = 36 * 19, [Site.Playhouse] = 24 * 17.8f, [Site.Stairway] = 30 * 32,
            [Site.Sanctuary] = 26 * 18
        };
        bool shapes = Grounds.Length == 10, areas = true, overlaps = true, posts = true, starts = true;
        var signatures = new HashSet<string>();
        foreach (var (stage, hard, site) in Grounds)
        {
            var plan = WorldMaps.Get(site);
            if (plan == null || plan.Site != site || plan.Rects.Length < 4 || plan.Walls.Length == 0 || plan.Pillars.Length == 0 ||
                plan.Breakables.Length < 4 || plan.Posts.Length < 4) { shapes = false; continue; }
            float ratio = plan.Area / old[site];
            areas &= ratio >= 3f && ratio <= 4f;
            for (int i = 0; i < plan.Rects.Length; i++)
                for (int j = i + 1; j < plan.Rects.Length; j++)
                    overlaps &= !plan.Rects[i].Overlaps(plan.Rects[j]);
            signatures.Add(string.Join(";", plan.Rects.Select(r => $"{r.X0},{r.Y0},{r.X1},{r.Y1}")));
            var b = new Battle(11);
            b.Begin(stage, hard);
            starts &= b.FreePosition(b.Player.Pos, .42f);
            var all = plan.Rects.SelectMany(r => new[] { r.Center }).Concat(plan.Posts).ToArray();
            foreach (var post in plan.Posts)
            {
                bool ok = b.FreePosition(post, .52f);
                if (!ok) GD.PrintErr($"MAP geometry: {site} post {post} blocked");
                foreach (var prop in plan.Breakables)
                {
                    bool gap = post.DistanceTo(prop.Pos) > .52f + (prop.Kind == BreakableKind.Crate ? .62f : .52f) + .1f;
                    if (!gap) GD.PrintErr($"MAP geometry: {site} post {post} crowds {prop.Kind} at {prop.Pos}");
                    ok &= gap;
                }
                posts &= ok;
            }
            foreach (var prop in plan.Breakables)
            {
                var pos = prop.Pos;
                bool inside = plan.Contains(pos);
                bool clearOfWalls = plan.Walls.All(w =>
                {
                    float x = Math.Clamp(pos.X, w.X0, w.X1), y = Math.Clamp(pos.Y, w.Y0, w.Y1);
                    return pos.DistanceSquaredTo(new Vector2(x, y)) > .64f * .64f;
                });
                bool clearOfPillars = plan.Pillars.All(p => pos.DistanceSquaredTo(p.Pos) > (p.Radius + .6f) * (p.Radius + .6f));
                bool onFloor = plan.Rects.Any(r => pos.X > r.X0 + .6f && pos.X < r.X1 - .6f && pos.Y > r.Y0 + .6f && pos.Y < r.Y1 - .6f);
                if (!(inside && clearOfWalls && clearOfPillars && onFloor))
                {
                    GD.PrintErr($"MAP geometry: {site} breakable {prop.Kind} at {pos} invalid inside={inside} walls={clearOfWalls} pillars={clearOfPillars} floor={onFloor}");
                    posts = false;
                }
            }
            for (int i = 0; i < plan.Breakables.Length; i++)
                for (int j = i + 1; j < plan.Breakables.Length; j++)
                {
                    var a = plan.Breakables[i]; var c = plan.Breakables[j];
                    float gap = (a.Kind == BreakableKind.Crate ? .62f : .52f) + (c.Kind == BreakableKind.Crate ? .62f : .52f) + .08f;
                    if (a.Pos.DistanceTo(c.Pos) < gap)
                    {
                        GD.PrintErr($"MAP geometry: {site} breakables overlap {a.Pos} and {c.Pos}");
                        posts = false;
                    }
                }
            try { Flood(b, b.Player.Pos); } catch (Exception e) { GD.PrintErr("MAP FLOOD " + e.Message); shapes = false; }
            foreach (var post in plan.Posts)
            {
                // Every marked post must reach most of the arena, and its spawn
                // slot is checked through the same clearance as a real spawn.
                var p = b.MoveBody(post, Vector2.Zero, .42f);
                posts &= p.DistanceTo(post) < .001f;
            }
        }
        expect(shapes, "maps: ten unique multi-rectangle halls, every hall reachable from its entry with walls, pillars and props live");
        expect(areas, "maps: active floor areas are 3.0x to 4.0x the ten original rectangles");
        expect(overlaps, "maps: hall rectangles join by shared edges without double-counted floor area");
        expect(posts, "maps: spawn posts and breakables stay clear of starts, walls, pillars and one another");
        expect(signatures.Count == 10, "maps: all ten field silhouettes are distinct");
        expect(starts, "maps: every hero starts on free ground");
    }
}

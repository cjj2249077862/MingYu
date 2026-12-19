using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Pure rules and geometry for the branching expedition: every door is a
// reachable walk-in point, every generated route is a legal two/three-way
// chain, and a room offers exactly one reward from one selection.
static class ExpeditionChecks
{
    static bool Reachable(Battle b, Vector2 start, Vector2 goal, float cell = .55f)
    {
        var plan = b.Field.Plan;
        int cols = (int)MathF.Ceiling(plan.Width / cell), rows = (int)MathF.Ceiling(plan.Depth / cell);
        var open = new bool[cols * rows];
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
                open[j * cols + i] = b.FreePosition(new Vector2(plan.MinX + (i + .5f) * cell, plan.MinY + (j + .5f) * cell), .42f);
        int Index(Vector2 p, out float near)
        {
            int result = -1; near = float.PositiveInfinity;
            for (int k = 0; k < open.Length; k++)
            {
                if (!open[k]) continue;
                var q = new Vector2(plan.MinX + (k % cols + .5f) * cell, plan.MinY + (k / cols + .5f) * cell);
                float d = q.DistanceSquaredTo(p);
                if (d < near) { near = d; result = k; }
            }
            return result;
        }
        int source = Index(start, out _);
        if (source < 0 || DistanceTo(source, plan, cols, cell, start) > .8f * .8f) return false;
        var seen = new bool[open.Length];
        var queue = new Queue<int>(); queue.Enqueue(source); seen[source] = true;
        while (queue.Count > 0)
        {
            int c = queue.Dequeue(), ci = c % cols, cj = c / cols;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int ni = ci + di, nj = cj + dj;
                    if (ni < 0 || nj < 0 || ni >= cols || nj >= rows) continue;
                    int id = nj * cols + ni;
                    if (!open[id] || seen[id]) continue;
                    if (di != 0 && dj != 0 && (!open[cj * cols + ni] || !open[nj * cols + ci])) continue;
                    seen[id] = true; queue.Enqueue(id);
                }
        }
        for (int k = 0; k < seen.Length; k++)
        {
            if (!seen[k]) continue;
            var q = new Vector2(plan.MinX + (k % cols + .5f) * cell, plan.MinY + (k / cols + .5f) * cell);
            if (q.DistanceSquaredTo(goal) < .68f * .68f) return true;
        }
        return false;
    }
    static float DistanceTo(int id, MapPlan plan, int cols, float cell, Vector2 target)
    {
        var q = new Vector2(plan.MinX + (id % cols + .5f) * cell, plan.MinY + (id / cols + .5f) * cell);
        return q.DistanceSquaredTo(target);
    }

    static void Layouts(Action<bool, string> expect)
    {
        bool free = true, connected = true, forward = true, distinct = true;
        foreach (var room in PaceChecks.Samples())
        {
            var site = room.Site;
            var layout = room.Layout;
            var b = new Battle(11); b.BeginRoom(room);
            bool ok = b.FreePosition(b.Player.Pos, .44f);
            var points = layout.Stations.Select(s => s.Center).ToArray();
            foreach (var p in layout.Gates.Concat(points).Concat(layout.Stations.Where(s => s.Wing.HasValue).Select(s => s.Wing.Value)))
            {
                if (!b.FreePosition(p, .61f)) { GD.PrintErr($"EXPEDITION geometry: {site} blocked route point {p}"); ok = false; }
                forward &= layout.Progress(p) > 2.2f;
            }
            float previous = 0;
            foreach (var p in points)
            {
                float delta = layout.Progress(p) - previous;
                if (delta <= 2.5f || delta > 12)
                    GD.PrintErr($"EXPEDITION spacing: {site} {room.Kind} {p} gap={delta}");
                forward &= delta > 2.5f && delta <= 12;
                previous = layout.Progress(p);
            }
            if (!ok) free = false;
            for (int i = 0; i < layout.Gates.Length; i++)
                for (int j = i + 1; j < layout.Gates.Length; j++)
                    distinct &= layout.Gates[i].DistanceTo(layout.Gates[j]) >= 4f;
            for (int i = 0; i < points.Length; i++)
                for (int j = i + 1; j < points.Length; j++)
                    distinct &= points[i].DistanceTo(points[j]) >= 1.35f;
            foreach (var gate in layout.Gates)
            {
                bool r = Reachable(b, layout.Entry, gate);
                if (!r) GD.PrintErr($"EXPEDITION geometry: {site} entry cannot reach gate {gate}");
                connected &= r;
            }
        }
        expect(free, "expedition: entries, gates, forward spawn points and flanks are clear with props live");
        expect(connected, "expedition: every gate is walkable from its room's entrance before breaking a crate");
        expect(forward, "expedition: every gate and enemy point lies ahead of the entrance");
        expect(distinct, "expedition: three gates and successive wave centres are spatially distinct");
    }

    static void Routes(Action<bool, string> expect)
    {
        bool depthOK = true, branchOK = true, rewardOK = true, eliteSchool = true, limitOK = true, finalOK = true;
        bool denseOK = ExpeditionCatalog.Opening().EnemyCount == 20 && ExpeditionCatalog.Opening().Groups.Length == 5;
        int minNormal = 999, maxNormal = 0, minElite = 999, maxElite = 0;
        int elites = 0, normals = 0, bosses = 0, schoolPicks = 0;
        foreach (Art baseArt in Disciplines.Schools)
            for (int seed = 0; seed < 60; seed++)
            {
                var run = new ExpeditionRun(baseArt, seed * 173 + (int)baseArt);
                var hero = new Fighter(); hero.Arts.Learn(baseArt);
                for (int depth = 1; depth <= ExpeditionRun.Floors - 1; depth++)
                {
                    if (run.Current.Depth != depth) depthOK = false;
                    if (run.Current.Kind == ExpeditionRoomKind.Boss) finalOK = false;
                    if (run.Current.Kind == ExpeditionRoomKind.Elite)
                    {
                        elites++;
                        minElite = Math.Min(minElite, run.Current.EnemyCount); maxElite = Math.Max(maxElite, run.Current.EnemyCount);
                        bool weaver = run.Current.Groups[0].Contains(Role.Weaver);
                        int expectedElite = depth >= 5 ? (weaver ? 28 : 30) : depth <= 2 ? 22 : (weaver ? 22 : 26);
                        denseOK &= run.Current.Groups.Length is >= 4 and <= 6 && run.Current.Groups.Length == run.Current.Layout.Stations.Length && run.Current.Groups.All(g => g.Length >= 3) &&
                            run.Current.EnemyCount == expectedElite &&
                            run.Current.Groups.SelectMany(g => g).Count(r => r is Role.Elite or Role.Weaver) == 1;
                    }
                    else
                    {
                        normals++;
                        minNormal = Math.Min(minNormal, run.Current.EnemyCount); maxNormal = Math.Max(maxNormal, run.Current.EnemyCount);
                        int expectedNormal = depth <= 1 ? 20 : depth == 2 ? 24 : depth <= 4 ? 28 : 32;
                        denseOK &= run.Current.Groups.Length is >= 4 and <= 6 && run.Current.Groups.Length == run.Current.Layout.Stations.Length && run.Current.Groups.All(g => g.Length >= 3) &&
                            run.Current.EnemyCount == expectedNormal;
                    }
                    int expected = depth == ExpeditionRun.Floors - 1 ? 2 : (depth + 1) is 3 or 5 ? 3 : 2;
                    branchOK &= run.Exits.Length == expected && run.Exits.Select(r => r.Site).Distinct().Count() == expected &&
                        run.Exits.Select(r => r.Name).Distinct().Count() == expected &&
                        run.Exits.All(r => r.Depth == depth + 1) && run.Exits.All(r => r.Site != run.Current.Site);
                    if (depth < ExpeditionRun.Floors - 1)
                        branchOK &= run.Exits.Count(r => r.Kind == ExpeditionRoomKind.Elite) == 1 &&
                            run.Exits.All(r => r.Kind is ExpeditionRoomKind.Normal or ExpeditionRoomKind.Elite);
                    else branchOK &= run.Exits.All(r => r.Kind == ExpeditionRoomKind.Boss);

                    hero.Life = 430 + seed % 350;
                    if (!run.PrepareReward(hero)) { rewardOK = false; continue; }
                    if (run.PrepareReward(hero)) rewardOK = false;
                    var offer = run.Offers[seed % run.Offers.Length];
                    int life = hero.Life, gifts = hero.Gifts.Count, ranks = hero.Arts.Total, artBefore = hero.Arts[offer.Art];
                    if (!run.TakeReward(Array.IndexOf(run.Offers, offer), hero)) { rewardOK = false; continue; }
                    if (run.RewardPending || run.TakeReward(0, hero)) rewardOK = false;
                    if (offer.Kind == ExpeditionRewardKind.Heal) rewardOK &= hero.Life == Math.Min(900, life + offer.Amount) && hero.Gifts.Count == gifts && hero.Arts.Total == ranks;
                    else if (offer.Kind == ExpeditionRewardKind.Gift) rewardOK &= hero.Life == life && hero.Gifts.Count == gifts + 1 && hero.Gifts.Distinct().Count() == hero.Gifts.Count && hero.Arts.Total == ranks;
                    else
                    {
                        schoolPicks++;
                        rewardOK &= hero.Life == life && hero.Gifts.Count == gifts && hero.Arts.Total == ranks + 1 && hero.Arts[offer.Art] == artBefore + 1;
                    }
                    if (run.Current.Kind == ExpeditionRoomKind.Elite && run.Offers.Any(o => o.Kind == ExpeditionRewardKind.School))
                        eliteSchool &= run.Offers.Length == 3 && run.Offers.All(o => o.Kind == ExpeditionRewardKind.School);
                    limitOK &= hero.Arts.Total <= Disciplines.Limit && run.ClearedRooms == depth;
                    // Bias toward every elite and toward the starting school to
                    // exercise the rank cap and its fallback reward.
                    int exit = seed % 2 == 0
                        ? Math.Max(0, Array.FindIndex(run.Exits, r => r.Kind == ExpeditionRoomKind.Elite))
                        : seed % run.Exits.Length;
                    if (!run.Advance(exit)) branchOK = false;
                }
                if (run.Current.Depth != ExpeditionRun.Floors || run.Current.Kind != ExpeditionRoomKind.Boss) finalOK = false;
                else
                {
                    bosses++;
                    if (run.PrepareReward(hero)) rewardOK = false;
                    finalOK &= run.DefeatBoss(hero) && run.Finished && run.ClearedRooms == ExpeditionRun.Floors && run.Exits.Length == 0 && !run.Advance(0);
                }
            }
        expect(depthOK, "expedition: generated runs advance one floor at a time through seven fights before the boss");
        expect(branchOK, "expedition: 180 seeds offer two or three distinct next rooms, one elite, and two final bosses");
        expect(rewardOK, "expedition: each cleared room offers one choice, applies exactly one heal/seal/school rank and cannot be claimed twice");
        expect(eliteSchool, "expedition: elite offers are the existing three schools' next ranks until the rank cap");
        expect(schoolPicks > 200 && elites > 250 && normals > 150 && bosses == 180, "expedition: stress sample covers normal, elite, mixed schools and boss completion");
        expect(limitOK, "expedition: learning never exceeds the five-rank total and cleared-room count matches depth");
        expect(finalOK, "expedition: every generated route ends in a boss room with no reward screen or exits after victory");
        expect(denseOK && maxNormal == 32 && maxElite == 30, $"expedition density: normals {minNormal}-{maxNormal}, elites {minElite}-{maxElite}, in 4-6 advancing squads");
    }

    static void ClearBeat(Action<bool, string> expect)
    {
        var beat = new RoomClearBeat();
        bool ok = !beat.Triggered && !beat.Active && beat.Rate == 1;
        beat.Start();
        ok &= beat.Triggered && beat.Active && !beat.Landed && Math.Abs(beat.Rate - RoomClearBeat.SlowRate) < .0001f;
        ok &= RoomClearBeat.Hold >= 1f && RoomClearBeat.DepartAt > RoomClearBeat.FanAt &&
            RoomClearBeat.Arrival > RoomClearBeat.DepartAt && RoomClearBeat.Total > RoomClearBeat.Arrival;
        beat.Advance(RoomClearBeat.FanAt);
        ok &= beat.Active && !beat.Landed && Math.Abs(beat.Rate - RoomClearBeat.SlowRate) < .0001f;
        beat.Advance(RoomClearBeat.Arrival - RoomClearBeat.FanAt);
        ok &= beat.Active && beat.Landed && Math.Abs(beat.Rate - RoomClearBeat.SlowRate) < .0001f;
        beat.Advance(.12f);
        ok &= beat.Active && beat.Rate > RoomClearBeat.SlowRate && beat.Rate < 1;
        beat.Advance(.4f);
        ok &= !beat.Active && Math.Abs(beat.Rate - 1) < .0001f && Math.Abs(beat.Elapsed - RoomClearBeat.Total) < .0001f;
        beat.Reset();
        ok &= !beat.Triggered && !beat.Active && !beat.Landed && beat.Rate == 1;
        expect(ok, "clear beat: whole-world slow lasts 1.00s plus 0.25s recovery; symbols land inside the slow and reset per room");

        var b = new Battle(279);
        b.Player.Arts.Learn(Art.Soul);
        b.BeginRoom(ExpeditionCatalog.Opening());
        bool triggered = false, slowOnly = true, finish = false;
        int frames = 0;
        for (; frames < 3600 && b.Player.Life > 0; frames++)
        {
            b.Step(1f / 60f, ArtRoutes.Play(b, Art.Soul));
            if (b.RoomClear.Triggered && !triggered)
            {
                triggered = true;
                slowOnly &= b.Player.Life > 0 && !b.Cleared && b.RoomClear.Active && !b.SlowMotion.Active &&
                    b.LastKillAt != b.JourneyRoom.Layout.Entry;
            }
            if (triggered)
            {
                slowOnly &= b.WorldRate > 0 && b.WorldRate <= 1;
                if (!b.RoomClear.Landed) slowOnly &= !b.Cleared;
            }
            if (b.Cleared)
            {
                finish = true;
                slowOnly &= b.RoomClear.Elapsed >= RoomClearBeat.Total - .00001f && b.RoomClear.Landed && !b.RoomClear.Active;
                break;
            }
        }
        expect(triggered && finish && slowOnly && b.Player.Life > 0 && b.Kills == ExpeditionCatalog.Opening().EnemyCount,
            "clear beat: final kill records its corpse, symbols fly for the full beat, and the room only becomes reward-ready after landing");
    }

    static void HealthCurve(Action<bool, string> expect)
    {
        var blade = new Mob(Role.Blade, Vector2.Zero, 1);
        var vanguard = new Mob(Role.Blade, Vector2.Zero, 1, vanguard: true);
        var elite = new Mob(Role.Elite, Vector2.Zero, 1);
        var king = new Mob(Role.King, Vector2.Zero, 1);
        bool ok = blade.Health == 220 && vanguard.Health == 150 && elite.Health == 1250 && king.Health == 8400 &&
            ExpeditionRun.RestHeal == 320 && ExpeditionCatalog.HealthScale(1) == 1f;
        float previous = 0;
        for (int depth = 1; depth <= ExpeditionRun.Floors; depth++)
        {
            float scale = ExpeditionCatalog.HealthScale(depth);
            ok &= scale >= 1f && scale > previous;
            Role role = depth == ExpeditionRun.Floors ? Role.King : Role.Blade;
            float raw = depth == ExpeditionRun.Floors ? king.Health : blade.Health;
            float expected = MathF.Max(1, MathF.Round(raw * scale));
            var scaled = new Mob(role, Vector2.Zero, 1, healthScale: scale);
            ok &= scaled.Health == expected && scaled.Life == expected && scaled.Health >= raw;
            // Old modes call Mob without a scale and must stay bit-identical.
            ok &= new Mob(role, Vector2.Zero, 1).Health == raw;
            previous = scale;
        }
        ok &= new Mob(Role.Elite, Vector2.Zero, 1, healthScale: ExpeditionCatalog.HealthScale(7)).Health == 2025 &&
            new Mob(Role.Weaver, Vector2.Zero, 1, healthScale: ExpeditionCatalog.HealthScale(6)).Health == 5032 &&
            new Mob(Role.King, Vector2.Zero, 1, healthScale: ExpeditionCatalog.HealthScale(8)).Health == 14700;
        expect(ok, "health curve: real 220 blade restored, every depth grows moderately (220..356 until boss 14700), legacy HP untouched");
    }

    static void AdvancingWaves(Action<bool, string> expect)
    {
        var b = new Battle(279);
        b.Player.Arts.Learn(Art.Orbit);
        var room = ExpeditionCatalog.Opening();
        b.BeginRoom(room);
        for (int frame = 0; frame < 3600 && b.Player.Life > 0; frame++)
        {
            if (b.Wave == 1 && b.Foes.Count(e => e.Alive) is > 0 and <= 3) break;
            // Wait at entry while the orbiting bells hit the first screen.
            b.Step(1f / 60f, new(Vector2.Zero, b.JourneyNextStation));
        }
        bool ok = b.Wave == 1 && b.Foes.Count(e => e.Alive) is > 0 and <= 3;
        var layout = room.Layout;
        Vector2 forward = layout.Forward;
        if (ok)
        {
            // Stand back at the entrance with the current pack reduced to 3:
            // the second station must stay empty until the hero advances.
            b.Player.Pos = layout.Entry; b.Player.Invincible = 30f;
            for (int frame = 0; frame < 45; frame++) b.Step(1f / 60f, new(Vector2.Zero, layout.Entry + Vector2.Up));
            ok &= b.Wave == 1 && b.Doors.Count == 0;
            // Advance near the next authored station: the next ring arms.
            b.Player.Pos = b.Bounds(b.JourneyNextStation - forward * 2f);
            b.Step(1f / 60f, new(Vector2.Zero, b.JourneyNextStation));
            ok &= b.Wave == 1 && b.Doors.Count > 0;
            int oldMax = b.Foes.Where(e => e.Alive).Select(e => e.Id).DefaultIfEmpty(0).Max();
            for (int frame = 0; frame < 90 && b.Wave < 2; frame++) b.Step(1f / 60f, new(Vector2.Zero, b.JourneyNextStation));
            var fresh = b.Foes.Where(e => e.Alive && e.Id > oldMax).ToArray();
            ok &= b.Wave == 2 && fresh.Length == room.Groups[1].Length;
            // No hold-fire radius: the new pack must start closing in at once.
            var distance = fresh.ToDictionary(e => e.Id, e => e.Pos.DistanceTo(b.Player.Pos));
            for (int frame = 0; frame < 36; frame++) b.Step(1f / 60f, new(Vector2.Zero, b.JourneyNextStation));
            bool engaged = fresh.Any(e => e.Alive && (e.Pos.DistanceTo(b.Player.Pos) < distance[e.Id] - .05f ||
                e.Intent is Intent.Wind or Intent.Strike or Intent.Impact));
            ok &= engaged;
            GD.Print($"ADVANCE wave2 fresh={fresh.Length} hero={b.Player.Pos} station={b.JourneyNextStation} engaged={engaged}");
        }
        expect(ok, "advancing waves: next pack waits for the hero to advance, then materialises already hostile (no idle-on-screen guard radius)");
    }

    public static void Run(Action<bool, string> expect)
    {
        Layouts(expect);
        StreetChecks.Run(expect);
        Routes(expect);
        ClearBeat(expect);
        HealthCurve(expect);
        AdvancingWaves(expect);
    }
}

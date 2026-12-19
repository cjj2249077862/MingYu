using Godot;
using System;
using System.Linq;

// Drives complete branching runs without guard input (the same three school
// policies as the legacy routes). Rewards and exits are chosen through the
// real ExpeditionRun rules; only combat inputs come from ArtRoutes.Play.
static class ExpeditionRoutes
{
    static int PickReward(Battle b, ExpeditionReward[] offers, Art focus)
    {
        // Take a heal below half health, otherwise specialize the starting
        // school. Once it is maxed the elite fallback yields seals naturally.
        if (b.Player.Life < 600 && Array.FindIndex(offers, o => o.Kind == ExpeditionRewardKind.Heal) is int heal and >= 0) return heal;
        if (Array.FindIndex(offers, o => o.Kind == ExpeditionRewardKind.School && o.Art == focus) is int school and >= 0) return school;
        if (Array.FindIndex(offers, o => o.Kind == ExpeditionRewardKind.Gift) is int gift and >= 0) return gift;
        if (Array.FindIndex(offers, o => o.Kind == ExpeditionRewardKind.School) is int other and >= 0) return other;
        return 0;
    }

    static int PickExit(ExpeditionRoom[] exits, int style)
    {
        // 0 = balanced (elite until the school is full), 1 = normal-only,
        // 2 = always take the elite door even after the rank cap.
        if (style == 2) return Math.Max(0, Array.FindIndex(exits, e => e.Kind == ExpeditionRoomKind.Elite));
        if (style == 1) return Math.Max(0, Array.FindIndex(exits, e => e.Kind == ExpeditionRoomKind.Normal));
        return 0;
    }

    static bool Play(Art art, int seed, int style)
    {
        var run = new ExpeditionRun(art, seed);
        var b = new Battle(279 + seed);
        var hero = b.Player;
        hero.Arts.Learn(art);
        b.BeginRoom(run.Current);
        int frames = 0, parries = 0;
        int spawned = 0, rooms = 0, peak = 0;
        bool allAhead = true, allSpawned = true, allHealth = true, grouped = true;
        float maxGateRun = 0;
        var roomTrail = new System.Collections.Generic.List<string>();
        int lastFrames = 0;
        b.Effects = n => { if (n.Kind == Effect.Defend) parries++; };
        while (!run.Finished && frames < 60 * 900 && hero.Life > 0)
        {
            int limit = 60 * 180;
            for (int f = 0; f < limit && !b.Cleared && hero.Life > 0; f++)
            {
                b.Step(1f / 60f, ArtRoutes.Play(b, art));
                peak = Math.Max(peak, b.Foes.Count(e => e.Alive));
                frames++;
            }
            if (hero.Life <= 0 || !b.Cleared)
            {
                GD.Print($"STOP {b.Field.Site} wave={b.Wave} at={hero.Pos} next={b.JourneyNextStation} foes={string.Join(',', b.Foes.Select(e => e.Pos))}");
                GD.Print($"EXPEDITION {art}/{seed}/{style} stopped depth={run.Current.Depth} kind={run.Current.Kind} room={run.Current.Name} life={hero.Life} foes={b.Foes.Count} kills={b.Kills} time={frames / 60f:0.0}s bossLife={b.Boss?.Life} gifts={string.Join(',', hero.Gifts.Select(Blessings.Name))} trail={string.Join(" | ", roomTrail)}");
                return false;
            }
            roomTrail.Add($"{run.Current.Depth}{run.Current.Kind.ToString()[0]} hp{hero.Life} {(frames - lastFrames) / 60f:0.0}s");
            lastFrames = frames;
            var log = b.JourneySpawnLog;
            allSpawned &= log.Count == run.Current.EnemyCount;
            spawned += log.Count;
            rooms++;
            var layout = run.Current.Layout;
            Vector2 forward = layout.Forward;
            foreach (var shot in log)
            {
                allAhead &= (shot.at - shot.hero).Dot(forward) > .25f;
                float raw = new Mob(shot.role, Vector2.Zero, 0).Health;
                float expectedHealth = MathF.Max(1, MathF.Round(raw * ExpeditionCatalog.HealthScale(run.Current.Depth)));
                allHealth &= shot.health == expectedHealth;
            }
            if (run.Current.Kind != ExpeditionRoomKind.Boss)
            {
                var stations = Enumerable.Range(0, run.Current.Groups.Length)
                    .Select(w => log.Where(s => s.wave == w).Select(s => (s.at - layout.Entry).Dot(forward)).DefaultIfEmpty(0).Average())
                    .ToArray();
                for (int w = 1; w < stations.Length; w++) grouped &= stations[w] > stations[w - 1] + 2.5f;
                int gateCount = run.Exits.Length;
                // The player may choose ANY shown gate, so measure the worst
                // case (the farthest open door), not merely the closest exit.
                float farthest = 0;
                for (int g = 0; g < gateCount; g++) farthest = Math.Max(farthest, b.LastKillAt.DistanceTo(layout.Gate(gateCount, g)));
                if (farthest > 12.5f) GD.Print($"GATE {b.Field.Site} farthest={farthest} corpse={b.LastKillAt} hero={hero.Pos} exit={layout.Gates[1]}");
                maxGateRun = Math.Max(maxGateRun, farthest);
            }
            if (run.Current.Kind == ExpeditionRoomKind.Boss)
            {
                run.DefeatBoss(hero);
                break;
            }
            run.PrepareReward(hero);
            int pick = PickReward(b, run.Offers, art);
            if (!run.TakeReward(pick, hero)) return false;
            int exit;
            if (style == 0 && (hero.Arts.Total >= Disciplines.Limit || hero.Life < 800))
                exit = Math.Max(0, Array.FindIndex(run.Exits, e => e.Kind == ExpeditionRoomKind.Normal));
            else exit = PickExit(run.Exits, style);
            if (style == 0 && hero.Arts.Total < Disciplines.Limit && hero.Life >= 800)
                exit = Math.Max(0, Array.FindIndex(run.Exits, e => e.Kind == ExpeditionRoomKind.Elite));
            if (!run.Advance(exit)) return false;
            b.BeginRoom(run.Current);
        }
        // R drags surviving light enemies to the hero before killing them, so
        // the final corpse can now be closer to the hero than the old static
        // backline. The farthest gate remains a short walk; allow for that
        // pull without relaxing any spawn, scaling, grouping or completion rule.
        bool won = run.Finished && hero.Life > 0 && allAhead && allSpawned && allHealth && grouped && maxGateRun <= 12.5f &&
            spawned == b.Kills && rooms == ExpeditionRun.Floors && spawned >= 180 && peak >= 11;
        GD.Print($"EXPEDITION {art} seed={seed} style={style} {(won ? "WIN" : "FAIL")} hp={hero.Life} kills={b.Kills} spawned={spawned} peakAlive={peak} forward={allAhead} complete={allSpawned} scaled={allHealth} grouped={grouped} maxGateRun={maxGateRun:0.0} parries={parries} arts={hero.Arts.Summary()} gifts={hero.Gifts.Count} time={frames / 60f:0.0}s route={string.Join(">", run.Visited.Select(r => r.Kind.ToString()[0]))}");
        GD.Print($"EXPEDITION TRAIL {art}/{seed}: {string.Join(" | ", roomTrail)}");
        return won;
    }
    public static void Run(Action<bool, string> expect)
    {
        // Kept small enough for the headless logic suite; the live menu tours
        // exercise both normal and elite rewards at presentation level.
        foreach (Art art in Disciplines.Schools)
            expect(Play(art, 17 + (int)art, 0), $"expedition route {art}: balanced elite/normal path to the boss without F");
        expect(Play(Art.Soul, 23, 1), "expedition route Soul: normal-only rewards and path to the boss");
        expect(Play(Art.Orbit, 29, 2), "expedition route Orbit: elite-heavy path reaches the boss after the rank cap");
    }
}

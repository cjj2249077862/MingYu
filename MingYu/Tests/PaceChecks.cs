using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Compare the same real door offers and unmodified inputs independently of
// reward rolls. The extended run repeats the checks early and late in a run.
static class PaceChecks
{
    internal static ExpeditionRoom[] Samples(int depth = 4)
    {
        var rng = new Random(5603);
        var rooms = new Dictionary<(Site, ExpeditionRoomKind), ExpeditionRoom>();
        int available = depth < 4 ? 19 : 20; // Weaver cannot be rolled yet.
        for (int roll = 0; roll < 500 && rooms.Count < available; roll++)
        {
            var previous = new ExpeditionRoom { Depth = depth - 1, Site = roll % 2 == 0 ? Site.LanternRow : Site.Crossroads };
            foreach (var room in ExpeditionCatalog.MakeExits(previous, [], rng))
                rooms.TryAdd((room.Site, room.Kind), room);
        }
        return rooms.Values.OrderBy(r => r.Site).ThenBy(r => r.Kind).ToArray();
    }

    static bool Play(ExpeditionRoom room, Art art)
    {
        var b = new Battle(5603);
        for (int i = 0; i < Math.Clamp(room.Depth - 1, 1, Disciplines.Limit); i++) b.Player.Arts.Learn(art);
        b.BeginRoom(room);
        int frame = 0, peak = 0, empty = 0, away = 0, longest = 0, total = 0, longestAway = 0;
        int gapWave = 0, wait = 0;
        Vector2 origin = default;
        float lateral = 0;
        var layout = room.Layout;
        var forward = layout.Forward;
        var trail = new List<string>();
        for (; frame < 5400 && !b.RoomClear.Triggered && b.Player.Life > 0; frame++)
        {
            int old = b.Wave;
            b.Step(1f / 60, ArtRoutes.Play(b, art));
            if (b.Wave != old) trail.Add($"{b.Wave}@{frame / 60f:0.00}s/{b.Player.Pos.X:0.0},{b.Player.Pos.Y:0.0}");
            if (b.Wave == 0 || b.RoomClear.Triggered) continue;
            peak = Math.Max(peak, b.Foes.Count);
            if (b.Foes.Count == 0)
            {
                if (empty == 0) { origin = b.Player.Pos; gapWave = b.Wave; wait = 0; }
                empty++; total++;
                wait++;
                longest = Math.Max(longest, empty);
            }
            else empty = 0;
            // Include the remaining approach after a telegraph disappears.
            // Stop at melee reach, a landed hit or a committed enemy attack.
            if (empty > 0 || away > 0)
            {
                if (b.Foes.Any(e => e.Pos.DistanceTo(b.Player.Pos) <= 4 || e.Life < e.Health ||
                    e.Intent is Intent.Wind or Intent.Strike or Intent.Impact))
                {
                    if (away > 120) GD.Print($"BREAK {room.Site} {room.Kind} {art} after={gapWave} wait={wait / 60f:0.00} gap={away / 60f:0.00} hero={origin}->{b.Player.Pos} post={layout.Stations[gapWave].Center}");
                    away = 0;
                }
                else longestAway = Math.Max(longestAway, ++away);
            }
            lateral = Math.Max(lateral, Math.Abs((b.Player.Pos - layout.Entry).Cross(forward)));
        }
        if (!b.RoomClear.Triggered) GD.Print($"STOP {room.Site} depth={room.Depth} wave={b.Wave} at={b.Player.Pos} next={b.JourneyNextStation} foes={string.Join(',', b.Foes.Select(e => e.Pos))}");
        float gate = layout.Gates.Max(g => g.DistanceTo(b.Player.Pos));
        GD.Print($"PACE {room.Site} {room.Kind} {art} hp={b.Player.Life} kills={b.Kills} peak={peak} time={frame / 60f:0.00} empty={total / 60f:0.00} longest={longest / 60f:0.00} contact={longestAway / 60f:0.00} side={lateral:0.0} gate={gate:0.0} trail={string.Join(" ", trail)}");
        return b.RoomClear.Triggered && b.Kills == room.EnemyCount && b.Player.Life > 0 &&
            longest <= 120 && longestAway <= 120 && gate <= 12.5f &&
            b.JourneySpawnLog.All(mark => (mark.at - mark.hero).Dot(forward) > .25f);
    }

    public static void Run(Action<bool, string> expect)
    {
        if (OS.GetCmdlineUserArgs().Contains("--extended"))
        {
            foreach (int depth in new[] { 2, 7 })
            {
                GD.Print($"PACE-DEPTH {depth}");
                var rooms = Samples(depth);
                expect(rooms.Length == (depth == 2 ? 19 : 20), $"pace: depth {depth} covers all available offers");
                foreach (var sample in rooms)
                    foreach (var art in Disciplines.Schools)
                        expect(Play(sample, art), $"pace: depth {depth} {sample.Site} {sample.Kind} {art} clears, forward, re-engages within 2s, all gates within 12.5m");
            }
            return;
        }
        var samples = Samples();
        expect(samples.Length == 20, "pace: normal and elite offers cover all ten arenas");
        foreach (var room in samples)
            foreach (var art in Disciplines.Schools)
                expect(Play(room, art), $"pace: {room.Site} {room.Kind} {art} clears, forward, re-engages within 2s, all gates within 12.5m");
    }
}

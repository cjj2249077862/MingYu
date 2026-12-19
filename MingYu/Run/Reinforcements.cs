using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

// Preview points are also the actual spawn points. The lanes alternate by
// wave, not by the number of random rolls used by damage numbers.
sealed partial class Battle
{
    static readonly Vector2 N = Vector2.Up, S = Vector2.Down, E = Vector2.Right, W = Vector2.Left;
    Vector2[] Gates() => (Stage, Hard, Wave) switch
    {
        (1, _, _) => [W, E],
        (2, false, 0) => [E],
        (2, false, 1) => [W],
        (2, false, _) => [W, E],
        (2, true, 0) => [N, S],
        (2, true, _) => [N, W + S, E + S],
        (3, _, 0) => [N],
        (3, _, 1) => [W, E],
        (3, _, 2) => [N, S, E],
        (3, _, _) => [W, N, E, S],
        (4, false, 0) => [N],
        (4, false, 1) => [S],
        (4, false, _) => [N, S],
        (4, true, 0) => [W + N, E + S],
        (4, true, 1) => [E + N, W + S],
        (4, true, _) => [S, W + N, E + N],
        _ => []
    };

    Vector2 GatePosition(Vector2 outward, int row, int size, Role role)
    {
        var normal = outward.Normalized();
        float spread = (row - (size - 1) * .5f) * 1.48f;
        // Start in two staggered ranks. Spear and spell users hold the back.
        float inset = role switch
        {
            Role.Caster => .56f,
            Role.Pike => 1.18f,
            Role.Elite => 2.9f,
            _ => 2.24f + (row % 2) * .82f
        };
        Vector2 gate = outward * new Vector2(Field.X, Field.Z);
        if (outward.LengthSquared() > 1) gate -= outward * (Field.Cut * .5f + 1.32f);
        return Bounds(gate - normal * inset + normal.Orthogonal() * spread);
    }

    // A player can dash into a marked lane before reinforcements arrive.
    // Slide that marker locally instead of teleporting the enemy across the map.
    Vector2 ClearEntry(Vector2 point, int index)
    {
        if (Field.Expanded)
            return Player.Pos.DistanceSquaredTo(point) >= 9f && FreePosition(point, .52f)
                ? point : ClearExpandedEntry(point, index);
        if (Player.Pos.DistanceSquaredTo(point) >= 9) return point;
        Vector2 inward = Dir(-Player.Pos, Vector2.Up);
        Vector2 away = Dir(point - Player.Pos, inward);
        Vector2 best = Bounds(Player.Pos + inward * 3.4f);
        float bestScore = float.PositiveInfinity;
        for (int j = 0; j < 16; j++)
        {
            var p = Bounds(Player.Pos + away.Rotated(j * Tau / 16) * 3.4f);
            if (p.DistanceSquaredTo(Player.Pos) < 10.2f) continue;
            float cost = p.DistanceSquaredTo(point);
            for (int k = 0; k < Doors.Count; k++)
                if (k != index && p.DistanceSquaredTo(Doors[k].point) < 1.18f) cost += 50;
            if (cost < bestScore) { best = p; bestScore = cost; }
        }
        return best;
    }

    Vector2 ClearExpandedEntry(Vector2 point, int index)
    {
        Vector2 inward = Dir(-Player.Pos, Vector2.Up);
        Vector2 away = Dir(point - Player.Pos, inward);
        Vector2 best = point;
        float bestScore = float.PositiveInfinity;
        for (int j = 0; j < 32; j++)
        {
            float angle = j * Tau / 32;
            var p = Bounds(Player.Pos + Vector2.FromAngle(angle) * (3.35f + (j % 3) * .42f));
            if (p.DistanceSquaredTo(Player.Pos) < 9f || !FreePosition(p, .52f)) continue;
            float cost = p.DistanceSquaredTo(point) + .35f * p.DistanceSquaredTo(Player.Pos + away);
            for (int k = 0; k < Doors.Count; k++)
                if (k != index && p.DistanceSquaredTo(Doors[k].point) < 1.44f) cost += 60;
            if (cost < bestScore) { bestScore = cost; best = p; }
        }
        return best;
    }

    Vector2 ExpandedGatePoint(int index, int wave, int groupSize, Role role)
    {
        var posts = Field.Plan.Posts;
        int count = posts.Length;
        int slot = (index + wave * 2 + Stage) % count;
        int ring = index / count;
        float angle = slot * 1.73f + ring * 2.18f + wave * .47f;
        float radius = .68f + ring * .92f + (role is Role.Elite or Role.Caster ? .18f : 0);
        var p = posts[slot] + Vector2.FromAngle(angle) * radius;
        if (FreePosition(p, .5f)) return p;
        for (int j = 0; j < 8; j++)
        {
            var q = posts[slot] + Vector2.FromAngle(angle + j * Tau / 8) * radius;
            if (FreePosition(q, .5f)) return q;
        }
        return Bounds(posts[slot]);
    }

    bool ScriptedDrill => Crowd && Formation is CrowdDrill.Melee or CrowdDrill.Gather or CrowdDrill.Toll;
    bool TrialOpening => InTrial && Wave <= 1;

    void ClearGates()
    {
        if (InExpedition) { RefreshJourneyEntries(); return; }
        if (Stage == Rooms.Finale || ScriptedDrill || InTrial && Wave == 0) return;
        for (int i = 0; i < Doors.Count; i++)
        {
            var (p, role) = Doors[i];
            Doors[i] = (ClearEntry(p, i), role);
        }
    }

    void PlanWave(bool first)
    {
        var lanes = Gates();
        // Preserve the original one roll per wave for repeatable hit FX.
        int roll = InTrial ? 0 : rand.Next(6);
        var group = groups[Wave];
        for (int i = 0; i < group.Length; i++)
        {
            Vector2 point;
            if (Stage == Rooms.Finale) point = new(1.53f, -1.54f);
            else if (Stage == 1 && Wave == 0) point = new((i - 1) * 2.1f, -2.5f - Abs(i - 1));
            else if (Field.Expanded) point = ExpandedGatePoint(i, Wave, group.Length, group[i]);
            else
            {
                int lane = i % lanes.Length, row = i / lanes.Length;
                int size = 1 + (group.Length - 1 - lane) / lanes.Length;
                point = GatePosition(lanes[lane], row, size, group[i]);
                if (!Training && Stage == 2 && roll >= 3) point.X *= -1;
            }
            Doors.Add((point, group[i]));
        }
        ClearGates();
        SpawnIn = first ? .43f : 1.2f;
    }

    void Spawn()
    {
        foreach (var spawn in Doors)
        {
            var p = spawn.point;
            if ((ScriptedDrill || InTrial && Wave == 0) && p.DistanceTo(Player.Pos) < 2.25f) p = -p;
            // Keep real base HP (no reduced-health vanguard blades in
            // expeditions); instead every expedition room applies the same
            // moderate depth growth to all of its enemies, including bosses.
            float healthScale = InExpedition ? ExpeditionCatalog.HealthScale(JourneyRoom.Depth) : 1f;
            var e = new Mob(spawn.role, p, ++serial, vanguard: Assault?.Number == 1, healthScale: healthScale);
            if (e.Boss && (Duel || InExpedition && JourneyRoom?.Kind == ExpeditionRoomKind.Boss)) AwakenKing(e);
            if (InExpedition) JourneySpawnLog.Add((Wave, p, Player.Pos, e.Kind, e.Health));
            if (Duel && e.Boss && Drill == DuelDrill.Break) e.Stance = 50;
            if (e.Kind == Role.Weaver && Play != null) Play.Master = e;
            e.Face = Dir(Player.Pos - p, Vector2.Down); Foes.Add(e);
            Fx(Effect.Ring, p, .86f, .32f, 0xf6a342);
        }
        if (Assault != null)
        {
            Wave = Assault.Number;
            Assault.Peak = System.Math.Max(Assault.Peak, Foes.Count);
        }
        else if (Lamps == null || Wave == 0) Wave++;
        Lamps?.Sources.Clear();
        Doors.Clear();
    }
}

using Godot;
using System;
using System.Linq;
using System.Collections.Generic;

static partial class NightChecks
{
    static void Stairs(Action<bool, string> expect)
    {
        var formations = StairAssault.Armies();
        expect(formations.Select(g => g.Length).SequenceEqual(new[] {16, 18, 20, 24, 18}) &&
            formations[1].Take(4).All(r => r == Role.Pike) && formations[2].Contains(Role.Caster) &&
            formations[2].Contains(Role.Elite) && formations[^1].Count(k => k == Role.Elite) == 2 &&
            StairAssault.Headcount == 96, "96 enemies in five groups with a spear line, ranged support and two captains");
        var b = new Battle(103);
        b.Begin(Rooms.Stairs, training: true);
        b.Step(Dt, new(Drum: true, MoveDir: Vector2.Zero, Cursor: Vector2.Up));
        expect(b.Assault.Beats == 0 && b.Doors.Count == 8 && !b.DrumReady, "G ignored before the first wave arrives");
        b.SpawnIn = 0;
        b.Step(Dt, new());
        bool vanguard = b.Foes.All(e => e.Health == 150);
        b.Foes.Clear();
        b.Step(Dt, new());
        expect(vanguard && b.Doors.Count == 8 && b.Wave == 1 && !b.Cleared && b.Assault.Sent == 16,
            "killing the first squad never skips its second rank");
        b.SpawnIn = 0;
        b.Step(Dt, new());
        b.Stop = .032f;
        b.Step(Dt, new(Vector2.Zero, Vector2.Up, Drum: true));
        bool held = b.DrumReady && b.Assault.Beats == 0;
        Wait(b, 2);
        expect(held && b.Assault.Beats == 1 && b.Assault.Number == 2 && !b.DrumReady &&
            b.Doors.Count > 0 && b.Player.Energy == 4, "hit stop buffers a single drum command without spending energy");

        // Keep the landing saturated and admit the next rank one place
        // at a time. Walk into a warning to exercise gate relocation.
        b = new Battle(315);
        b.Begin(Rooms.Stairs, training: true);
        var seen = new HashSet<int>();
        var expected = formations.SelectMany(g => g).ToArray();
        bool cap = true, safe = true, noSkip = true, unique = true;
        for (int tick = 0; tick < 9600 && seen.Count < expected.Length; tick++)
        {
            if (b.Foes.Count >= StairAssault.Limit) b.Foes.RemoveAt(0);
            if (b.Doors.Count > 0)
            {
                b.Player.Pos = b.Doors[0].point;
                b.Step(Dt, new(Vector2.Zero, Vector2.Up));
                safe &= b.Doors.All(d => d.point.DistanceTo(b.Player.Pos) >= 3 &&
                    d.point.DistanceSquaredTo(b.Bounds(d.point)) < .00001f);
                b.SpawnIn = 0;
            }
            b.Step(Dt, new(Vector2.Zero, Vector2.Up, Drum: true));
            foreach (var actor in b.Foes)
            {
                actor.Stagger = 50;
                if (seen.Add(actor.Id)) unique &= actor.Id <= expected.Length && expected[actor.Id - 1] == actor.Kind;
            }
            cap &= b.Foes.Count + b.Doors.Count <= StairAssault.Limit;
            noSkip &= !b.Cleared && b.Assault.Sent == seen.Count + b.Doors.Count;
        }
        expect(cap && b.Assault.Peak == StairAssault.Limit && b.Assault.Sent == 96 && seen.Count == 96 &&
            unique && noSkip, "saturated staircase never exceeds the cap or drops, duplicates or reorders a slot");
        expect(safe && b.Assault.Beats == 4 && b.Assault.Grade == "响彻九霄" && !b.DrumReady,
            "safe marked arrivals and only four early calls even with repeated G");
        b.Foes.RemoveRange(1, b.Foes.Count - 1);
        Wait(b, 98);
        bool locked = !b.Cleared;
        b.Foes.Clear();
        Wait(b, 100);
        expect(locked && b.Cleared && b.Assault.Number == 5, "the last living warrior keeps the temple gate shut");

        foreach (bool call in new[] { false, true })
        {
            b = new Battle(279);
            b.Begin(Rooms.Stairs, training: true);
            for (int i = 0; i < 5; i++) b.Player.Arts.Learn(Art.Mountain);
            for (int tick = 0; tick < 60 * 120 && !b.Cleared; tick++)
                b.Step(Dt, ArtRoutes.Play(b, Art.Mountain) with { Drum = call && b.DrumReady });
            expect(b.Cleared && b.Assault.Fallen == b.Kills && b.Kills == 96 && b.Doors.Count == 0 &&
                b.Foes.Count == 0 && b.Assault.Peak <= StairAssault.Limit && (call ? b.Assault.Beats > 0 : b.Assault.Beats == 0),
                $"full Mountain assault, early waves={call}, kills={b.Kills}, peak={b.Assault.Peak}, beats={b.Assault.Beats}");
        }
    }
}

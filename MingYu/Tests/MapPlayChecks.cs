using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;

// Movement, routing and breakable interaction against the real campaign
// layouts. Uses Battle.Step with ordinary commands: no test-only damage paths.
static class MapPlayChecks
{
    const float Dt = 1f / 60;
    static readonly Command Idle = new(Vector2.Zero, new(0, 5));
    static readonly Vector2 North = Vector2.Up;

    static Battle Arena(int stage = Rooms.Siege, bool hard = false)
    {
        var b = new Battle(511);
        b.Begin(stage, hard);
        b.Doors.Clear();
        b.Wave = b.Waves;
        b.Foes.Clear();
        b.Foes.Add(new Mob(Role.Blade, new Vector2(15, -18), 900) { SpawnTime = 0, Stagger = 5000 });
        var p = b.Player;
        p.Energy = 4;
        return b;
    }

    static void Advance(Battle b, Command c, int ticks)
    {
        for (int i = 0; i < ticks; i++) b.Step(Dt, c);
    }

    static void Walk(Battle b, Vector2 direction, int ticks, bool dodge = false)
    {
        for (int i = 0; i < ticks; i++)
            b.Step(Dt, new Command(direction, b.Player.Pos + direction * 4, Dodge: dodge && i == 0));
    }

    static void Sweep(Battle b, Vector2 target)
    {
        b.Step(Dt, new Command(Vector2.Zero, target, Swing: true));
        for (int i = 0; i < 70 && (b.Player.Action != Move.Free || b.Stop > 0); i++) b.Step(Dt, Idle);
    }

    static void ChargeSlam(Battle b, Vector2 target)
    {
        for (int i = 0; i < 50; i++) b.Step(Dt, new Command(Vector2.Zero, target, Held: true));
        b.Step(Dt, new Command(Vector2.Zero, target, Release: true));
        for (int i = 0; i < 90 && (b.Player.Action != Move.Free || b.Stop > 0); i++) b.Step(Dt, Idle);
    }

    public static void Run(Action<bool, string> expect)
    {
        var plan = WorldMaps.Get(Site.Bridgehead);
        var wall = plan.Walls[0];
        // Solid wall: walking north stops at its south face, then diagonal
        // input slides along the face until the player clears the corner.
        var b = Arena();
        var hero = b.Player;
        hero.Pos = new Vector2(wall.Center.X, wall.Y1 + 2.05f);
        Walk(b, North, 130);
        float face = wall.Y1 + Battle.BodyRadius;
        bool stopped = Abs(hero.Pos.Y - face) < .065f && hero.Pos.X < wall.Center.X + .02f && hero.Pos.X > wall.Center.X - .02f;
        Walk(b, new Vector2(1, -.62f).Normalized(), 130);
        bool slid = hero.Pos.X > wall.X1 + Battle.BodyRadius + .25f && hero.Pos.Y < wall.Y0 &&
            b.FreePosition(hero.Pos, Battle.BodyRadius);
        expect(stopped && slid, "maps: a solid stone wall stops walking, then diagonal input slides around its corner");

        // Pillar: normal movement and a dash both stop at the stone base.
        b = Arena();
        hero = b.Player;
        var pillar = plan.Pillars[0];
        hero.Pos = pillar.Pos + new Vector2(0, 2.6f);
        Walk(b, North, 120);
        float reach = pillar.Radius + Battle.BodyRadius;
        bool heldWalk = Abs(hero.Pos.DistanceTo(pillar.Pos) - reach) < .065f &&
            Abs(hero.Pos.X - pillar.Pos.X) < .03f && b.FreePosition(hero.Pos, Battle.BodyRadius);
        b = Arena();
        hero = b.Player;
        hero.Pos = pillar.Pos + new Vector2(0, 3.1f);
        Walk(b, North, 30, dodge: true);
        bool heldDash = hero.Pos.DistanceTo(pillar.Pos) >= reach - .002f &&
            hero.Pos.Y > pillar.Pos.Y && Abs(hero.Pos.DistanceTo(pillar.Pos) - reach) < .4f;
        expect(heldWalk && heldDash, "maps: rounded stone pillars block walking and dashing at their visible base");

        // Crate: two distinct light hits break it (86 + heavy), while its
        // intact collider blocks the lane; after destruction the lane opens.
        plan = WorldMaps.Get(Site.Bridgehead);
        b = Arena();
        var crateSpec = plan.Breakables.First(p => p.Kind == BreakableKind.Crate);
        var crate = b.Breakables.Single(p => p.Spec.Kind == BreakableKind.Crate && p.Pos == crateSpec.Pos);
        hero = b.Player;
        hero.Pos = crate.Pos + new Vector2(0, 2.35f);
        Sweep(b, crate.Pos);
        bool cracked = crate.Alive && crate.Health == crate.MaxHealth - 86 && crate.Flash >= 0;
        hero.Pos = crate.Pos + new Vector2(0, 1.7f);
        Walk(b, North, 45);
        float crateFace = crate.Pos.Y + crate.Radius + Battle.BodyRadius;
        bool blocked = hero.Pos.Y >= crateFace - .002f && hero.Pos.Y - crateFace < .12f;
        ChargeSlam(b, crate.Pos);
        bool broken = !crate.Alive && crate.Health == 0 && b.FreePosition(crate.Pos, Battle.BodyRadius);
        float before = hero.Pos.Y;
        Walk(b, North, 50);
        bool opened = hero.Pos.Y < before - 1.6f && hero.Pos.Y < crate.Pos.Y - .1f;
        expect(cracked, "maps: a wooden crate survives one light sweep with visible damage but not full health");
        expect(blocked && broken && opened,
            "maps: an intact crate blocks the lane; a charged slam breaks it and reopens the path");

        // Barrel: lower health, one light sweep breaks it and emits the
        // wooden fracture feedback. The neighbouring crate remains intact.
        b = Arena();
        var barrelSpec = plan.Breakables.First(p => p.Kind == BreakableKind.Barrel);
        var barrel = b.Breakables.Single(p => p.Spec.Kind == BreakableKind.Barrel && p.Pos == barrelSpec.Pos);
        var sounds = new List<Sound>();
        var effects = new List<Notice>();
        b.Audio = sounds.Add;
        b.Effects = effects.Add;
        hero = b.Player;
        hero.Pos = barrel.Pos + new Vector2(0, 2.3f);
        Sweep(b, barrel.Pos);
        bool smashed = !barrel.Alive && sounds.Contains(Sound.Crack) &&
            effects.Any(n => n.Kind == Effect.Smash && n.Tint == 0xb57942 && n.Duration > .5f) &&
            b.Breakables.Any(p => p.Alive);
        expect(smashed, "maps: a wooden barrel breaks in one sweep with debris, amber dust and crack feedback");

        // Flow routing: an enemy on the far side of a solid market screen
        // must go around it instead of pressing into the wall forever.
        b = Arena(1);
        hero = b.Player;
        var screen = WorldMaps.Get(Site.Crossroads).Walls[0];
        hero.Pos = new Vector2(13, screen.Center.Y);
        hero.Life = 900;
        b.Foes.Clear();
        b.Foes.Add(new Mob(Role.Blade, new Vector2(-15, screen.Center.Y), 77) { SpawnTime = 0, Clock = 6, Stagger = 0 });
        var foe = b.Foes[0];
        float startX = foe.Pos.X;
        for (int i = 0; i < 420 && foe.Pos.X < screen.Center.X; i++) b.Step(Dt, Idle);
        bool navigated = foe.Pos.X > screen.Center.X && b.FreePosition(foe.Pos, foe.Radius) &&
            foe.Pos.DistanceTo(hero.Pos) < hero.Pos.X - startX;
        expect(navigated, "maps: a foe behind a solid wall pathfinds around the corner toward the hero");
    }
}

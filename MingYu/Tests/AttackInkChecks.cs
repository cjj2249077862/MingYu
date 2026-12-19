using Godot;
using System;
using System.Linq;

static class AttackInkChecks
{
    const float Dt = 1f / 60;

    public static void Run(Node parent, Action<bool, string> expect)
    {
        var stage = new Node3D();
        parent.AddChild(stage);
        try
        {
            var ink = new AttackInk(stage);
            var b = new Battle(279) { EnemyReleased = ink.Release };
            b.Begin(Rooms.Finale);
            b.Doors.Clear();
            b.Wave = b.Waves;
            b.Foes.Clear();
            var captain = new Mob(Role.Elite, Vector2.Zero, 7) { SpawnTime = 0, Clock = 0 };
            b.Foes.Add(captain);
            b.Player.Pos = Vector2.Right * 3;

            void Step(bool guard = false)
            {
                b.Step(Dt, new(Vector2.Zero, captain.Pos, Guard: guard));
                ink.Draw(b);
            }
            Step();
            var line = new AttackMark(captain);
            for (int i = 0; i < 90 && captain.Intent == Intent.Wind; i++) Step();
            expect(line.Linear && !line.Floor && line.Linked && line.HalfWidth == .58f &&
                captain.Intent == Intent.Strike && ink.Releases.Count == 0,
                "ink: no impact during the windup or on the release pose");
            for (int i = 0; i < 6; i++) Step();
            var opening = ink.Releases.Single();
            expect(opening.Mark == line && opening.Start == b.WorldClock && b.Player.Life == 790,
                "ink: thrust keeps the exact warning footprint and starts on the damage tick");

            b.Player.Pos = Vector2.Left * 2.6f;
            for (int i = 0; i < 4; i++) Step();
            var follow = new AttackMark(captain);
            expect(captain.Intent == Intent.Wind && follow.Attack == Strike.Follow &&
                follow.Aim.Dot(line.Aim) < -.99f && ink.Releases.Single().Mark == line &&
                stage.GetChildren().OfType<MeshInstance3D>().Count(m => m.Visible) == 2,
                "ink: return windup can face away while the first stroke stays in place");
            for (int i = 0; i < 3; i++) Step();
            expect(opening.StrokePhase(b.WorldClock) == 1 && opening.Phase(b.WorldClock) < 1 &&
                stage.GetChildren().OfType<MeshInstance3D>().Count(m => m.Visible) == 1,
                "ink: linked stroke retires before its sparks to leave the next warning clear");
            for (int i = 0; i < 70 && captain.Intent != Intent.Impact; i++) Step(captain.TimeToHit <= .085f);
            var stunned = ink.Releases.Single();
            Step();
            expect(stunned.Mark == follow && b.Player.Life == 790 && b.Stop > 0 &&
                stunned.Phase(b.WorldClock) == 0 && ink.Releases.Count == 1,
                "ink: parry freezes one backhand at contact without replaying it");
            ink.Clear();
            expect(ink.Releases.Count == 0 && !stage.GetChildren().OfType<MeshInstance3D>().Any(m => m.Visible),
                "ink: changing rooms hides every mark and clears pending embers");

            var king = new Mob(Role.King, Vector2.Zero, 8) { SpawnTime = 0, Intent = Intent.Wind,
                Attack = Strike.Cleave, Aim = Vector2.Down, Clock = Dt, Duration = 1, Angle = 1.07f, AttackDist = 5.53f };
            b.Foes.Clear();
            b.Foes.Add(king);
            b.Stop = 0;
            b.Break(king, 100);
            Step();
            expect(king.Intent == Intent.Broken && ink.Releases.Count == 0,
                "ink: an interrupted warning never emits a phantom stroke");

            var caster = new Mob(Role.Caster, new(3, 0), 9) { SpawnTime = 0, Clock = 0 };
            b.Foes.Add(caster);
            Step();
            var seal = new AttackMark(caster);
            int life = b.Player.Life;
            b.Player.Pos += Vector2.Up * 3;
            for (int i = 0; i < 180 && ink.Releases.Count == 0; i++) Step();
            expect(seal.Floor && ink.Releases.Single().Mark == seal && b.Player.Life == life &&
                ink.Releases[0].ContactHeight == AttackWarnings.Height && !caster.Covers(b.Player.Pos),
                "ink: sidestepping a hex leaves its undamaging burst at the original seal");
        }
        finally { stage.Free(); }
    }
}

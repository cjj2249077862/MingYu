using Godot;
using System;
using System.Linq;

// One physics tick per frame. The first two shots use identical movement,
// dodge and skill inputs. Other shots enter each real campaign layout fresh.
public partial class Main
{
    bool fieldMovie;
    int fieldClip, fieldTick;
    float maxAimError;
    static readonly (int stage, bool hard, int duration, string name)[] FieldClips =
    [
        (3, false, 233, "compact"), (3, false, 258, "bridgehead"),
        (1, false, 167, "street"), (2, false, 205, "lantern"),
        (2, true, 239, "sealed"), (4, false, 228, "causeway"),
        (4, true, 231, "reverse"), (Rooms.Finale, false, 242, "temple")
    ];

    Command FieldInput(int tick)
    {
        Vector2 p = Fight.Player.Pos;
        if (fieldClip <= 1 && tick < 220)
        {
            Vector2 run = new Vector2(1, -.78f).Normalized();
            var motion = tick < 150 ? run : tick is >= 173 and < 191 ? -run : Vector2.Zero;
            var aim = tick < 142 ? run : new Vector2(-1, .48f).Normalized();
            return new(motion, p + aim * 4.7f, Dodge: tick is 45 or 104, Q: tick == 152, R: tick == 192);
        }
        if (fieldClip == 2 && tick < 54)
            return new(Vector2.Up, new(0, -4));
        if (fieldClip == 3 && tick < 97)
            return new(Vector2.Right, p + Vector2.Right * 4, Dodge: tick == 38);
        if (fieldClip is 4 or 5 && tick < 100)
            return new(Vector2.Up, new(0, -9), Held: tick >= 29 && tick < 95, Release: tick == 95);
        if (fieldClip == 6 && tick < 96)
            return new(new(-1, -.82f), new(-10, -8), Dodge: tick == 56);
        if (fieldClip == 7)
        {
            var boss = Fight.Boss;
            bool press = boss?.Intent == Intent.Strike && boss.Clock is > .045f and < .056f;
            if (Fight.Player.Counter > 0 && Fight.Player.Counter < .72f)
                return new(Vector2.Zero, boss.Pos, E: true);
            return new(Vector2.Zero, boss?.Pos ?? Vector2.Up, GuardPressed: press);
        }
        return Autoplay.Decide(Fight);
    }

    void FieldTour()
    {
        try
        {
            var clip = FieldClips[fieldClip];
            if (fieldTick == 0)
            {
                if (fieldClip == 0) { Send(Key.T); Send(Key.Key4); }
                else if (fieldClip == 1) Send(Key.T);
                else Begin(clip.stage, clip.hard, fresh: true);
                if (fieldClip <= 1 && Fight.Field.Fixed != (fieldClip == 0))
                    throw new Exception("Did not switch practice floor");
            }
            if (Page != Screen.Fight) throw new Exception($"Early end to {clip.name} at {fieldTick}");
            if (fieldTick > 2)
            {
                // Compare with Godot's camera, not just two inverse formulas.
                Vector2 test = Fight.Player.Pos + new Vector2(.82f, -.63f);
                var actual = GetViewport().GetCamera3D().UnprojectPosition(Figure.W(test));
                maxAimError = Math.Max(maxAimError, View.Project(test).DistanceTo(actual));
                if (fieldTick == 8) GD.Print($"PROJECTION {actual} vs {View.Project(test)}");
            }
            if (fieldTick is 42 or 99 or 136 or 157 or 185 or 223)
            {
                GD.Print($"FIELD {clip.name} {fieldTick} hero={Fight.Player.Pos} center={Fight.Camera.Center} " +
                    $"wave={Fight.Wave} life={Fight.Player.Life} kills={Fight.Kills}");
                if (previewPath != null) TourShot($"field-{clip.name}-{fieldTick}");
            }
            StepGame(1 / 60f, FieldInput(fieldTick));
            if (++fieldTick < clip.duration) return;
            if (fieldClip == 0 && Fight.Camera.Center != new Vector2(0, -.48f) ||
                fieldClip == 1 && Fight.Camera.Center.X < 5)
                throw new Exception("Wrong field camera");
            fieldTick = 0;
            if (++fieldClip < FieldClips.Length) return;
            GD.Print($"FIELD TOUR projection error={maxAimError:F4}px");
            if (maxAimError > .25f) throw new Exception("Rendered camera and ground projection diverged");
            fieldMovie = false;
            GD.Print("FIELD TOUR PASS");
            Shutdown();
        }
        catch (Exception e)
        {
            fieldMovie = false;
            GD.PrintErr("FIELD TOUR FAIL ", e);
            GetTree().Quit(1);
        }
    }
}

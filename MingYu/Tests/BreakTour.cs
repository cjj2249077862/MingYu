using Godot;
using System;

// Visual acceptance for destructible cover in the real Bridgehead arena.
// Uses the public game step with scripted left/right mouse input only.
public partial class Main
{
    bool breakMovie, breakShot, breakCharging;
    int breakPhase, breakTick;
    BreakableState breakTarget;
    const float BreakDt = 1f / 60;
    static readonly Command BreakIdle = new(Vector2.Zero, new(0, 1));

    void BreakTourShot(string name)
    {
        if (previewPath != null) TourShot(name);
    }

    void BreakTour()
    {
        try
        {
            if (breakPhase == 0 && breakTick == 0 && breakTarget == null)
            {
                Begin(Rooms.Siege, fresh: true);
                var b = Fight;
                b.Doors.Clear(); b.Wave = b.Waves; b.Foes.Clear();
                b.Foes.Add(new Mob(Role.Blade, new Vector2(15, -18), 900) { SpawnTime = 0, Stagger = 5000 });
                breakTarget = b.Breakables[0];
                b.Player.Pos = breakTarget.Pos + new Vector2(0, 1.7f);
                b.Player.Face = Vector2.Up;
                RoomIntro = 0; PageAge = 10;
                breakPhase = 1;
                return;
            }
            var target = breakTarget;
            var h = Fight.Player;
            if (breakPhase == 1)
            {
                StepGame(BreakDt, BreakIdle);
                if (++breakTick == 28)
                {
                    BreakTourShot("map-crate-intact");
                    breakPhase = 2; breakTick = 0;
                }
                return;
            }
            if (breakPhase == 2)
            {
                StepGame(BreakDt, breakTick == 0
                    ? new Command(Vector2.Zero, target.Pos, Swing: true) : BreakIdle);
                breakTick++;
                if (target.Health < target.MaxHealth)
                {
                    breakShot = true; breakPhase = 3; breakTick = 0; breakCharging = false;
                }
                return;
            }
            if (breakPhase == 3)
            {
                if (breakShot)
                {
                    breakShot = false;
                    BreakTourShot("map-crate-damaged");
                    GD.Print($"BREAK crate damaged health={target.Health}/{target.MaxHealth}");
                }
                if (!breakCharging)
                {
                    if (h.Action != Move.Free || Fight.Stop > 0)
                    {
                        StepGame(BreakDt, BreakIdle);
                        return;
                    }
                    breakCharging = true;
                    breakTick = 0;
                }
                if (breakTick < 52)
                {
                    StepGame(BreakDt, new Command(Vector2.Zero, target.Pos, Held: true));
                    breakTick++;
                    return;
                }
                if (breakTick == 52)
                {
                    StepGame(BreakDt, new Command(Vector2.Zero, target.Pos, Release: true));
                    breakTick++;
                    return;
                }
                StepGame(BreakDt, BreakIdle);
                breakTick++;
                if (!target.Alive)
                {
                    breakShot = true; breakPhase = 4;
                }
                else if (breakTick > 190) throw new Exception($"Crate never broke; action={h.Action} charge={h.Charge:F3} hp={target.Health}");
                return;
            }
            if (breakPhase == 4)
            {
                if (breakShot)
                {
                    breakShot = false;
                    BreakTourShot("map-crate-shattered");
                }
                GD.Print($"BREAK crate destroyed alive={target.Alive} health={target.Health}");
                if (target.Alive || target.Health != 0) throw new Exception("Crate did not break");
                GD.Print("BREAK TOUR PASS intact / damaged / shattered");
                breakMovie = false;
                Shutdown();
            }
        }
        catch (Exception error)
        {
            breakMovie = false;
            GD.PrintErr("BREAK TOUR FAIL ", error);
            GetTree().Quit(1);
        }
    }
}

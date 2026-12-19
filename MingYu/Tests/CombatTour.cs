using Godot;
using System;

// Render one live physics step per movie frame. These are the same practice
// rooms available from T, with only the cursor and buttons scripted.
public partial class Main
{
    bool combatMovie;
    int take, tick, movieFrame;
    static readonly (int frames, int hits, int kills)[] Shots =
        [(153, 9, 3), (136, 3, 3), (138, 7, 0), (155, 14, 6), (154, 12, 12)];

    void CombatShot()
    {
        // Capture the previous completed frame, before stepping the scene.
        string name = movieFrame switch
        {
            71 => "sweep", 115 => "leap", 233 => "charge", 272 => "slam",
            394 => "pulse", 549 => "detonate",
            670 => "toll-inhale-start", 680 => "toll-inhale-middle", 687 => "toll-inhale-end",
            689 => "toll-contact", 690 => "toll-contact-hold", 692 => "toll-contact-fly",
            696 => "toll-contact-wave", 701 => "toll-contact-out", 714 => "toll", 728 => "toll-fade", _ => null
        };
        if (name != null) TourShot(name);
    }

    void CombatTour()
    {
        try
        {
            if (previewPath != null) CombatShot();
            if (tick == 0)
            {
                if (take == 0) Send(Key.T);
                Send(take switch { 0 or 1 => Key.Key1, 2 or 3 => Key.Key2, _ => Key.Key3 });
                if (Page != Screen.Fight || !Fight.Crowd || Fight.Kills != 0 || Fight.Player.Energy != 4 ||
                    Fight.Player.CoolE > 0 || Fight.Player.Gifts.Count != 0)
                    throw new Exception("Unclean practice start");
            }
            if (Page != Screen.Fight)
                throw new Exception($"Unexpected end of take {take}, tick {tick}");
            var h = Fight.Player;
            var cursor = h.Pos + Vector2.FromAngle(-.45f) * 1.95f;
            var cmd = new Command(Vector2.Zero, cursor);
            cmd = take switch
            {
                0 => cmd with { Swing = tick >= 57 && tick < 115 },
                1 => cmd with { Held = tick >= 31 && tick < 92, Release = tick == 92 },
                2 => cmd with { E = tick == 83 },
                3 => cmd with { Swing = tick == 76, E = tick == 97,
                    Dodge = tick == 135, MoveDir = tick == 135 ? Vector2.Up : Vector2.Zero },
                _ => cmd with { R = tick == 84 }
            };
            int kills = Fight.Kills, combo = h.Combo;
            bool connected = h.Connected;
            StepGame(1 / 60f, cmd);
            if (Fight.Kills != kills || h.Combo != combo || h.Connected && !connected)
                GD.Print($"CONTACT {movieFrame} {h.Action}/{h.Chain} age={h.Age:F3} combo={h.Combo} kills={Fight.Kills} stop={Fight.Stop:F3}");
            movieFrame++;
            var expected = Shots[take];
            if (++tick < expected.frames) return;
            GD.Print($"TAKE {take} frame={movieFrame} hits={h.Combo} kills={Fight.Kills} life={h.Life}");
            if (h.Combo != expected.hits || Fight.Kills != expected.kills || h.Life != 900)
                throw new Exception($"Unexpected combat result in take {take}");
            tick = 0;
            if (++take < Shots.Length) return;
            combatMovie = false;
            GD.Print("COMBAT TOUR PASS");
            Shutdown();
        }
        catch (Exception error)
        {
            GD.PrintErr("COMBAT TOUR FAIL ", error);
            combatMovie = false;
            GetTree().Quit(1);
        }
    }

    void VerifyCrowdShortcuts()
    {
        Send(Key.T);
        if (Fight.Field.Site != Site.Bridgehead || !Fight.Field.Expanded || Fight.Field.Width <= 36) throw new Exception("T did not open the bridgehead");
        Send(Key.Key4);
        if (Fight.Formation != CrowdDrill.Compact || !Fight.Field.Fixed || Fight.Waves != 4 || Fight.Doors.Count != 6)
            throw new Exception("Old floor not available");
        Send(Key.Escape); Send(Key.T);
        if (Page != Screen.Pause || !Fight.Field.Fixed) throw new Exception("Pause lost the selected field");
        Send(Key.Escape);
        FinishPracticeRoom();
        if (Page != Screen.PracticeDone || Fight.Kills != 36 || Prefs.Stage != 0)
            throw new Exception("Compact practice or records");
        PageAge = 1; Send(Key.Enter);
        if (Fight.Formation != CrowdDrill.Compact || !Fight.Field.Fixed || Fight.Kills > 0)
            throw new Exception("Compact retry");
        Send(Key.T);
        if (Fight.Field.Site != Site.Bridgehead || Fight.Camera.Center != new Vector2(0, -.48f))
            throw new Exception("Bridgehead or camera did not reset");
        GD.Print("FIELD PASS T / 4 / pause / 36 kills / replay / follow reset");
        foreach (var (key, drill) in new[] { (Key.Key1, CrowdDrill.Melee), (Key.Key2, CrowdDrill.Gather), (Key.Key3, CrowdDrill.Toll) })
        {
            Send(key);
            if (Fight.Formation != drill || Fight.Waves != 1 || Fight.Player.Energy != 4 || Fight.Kills != 0)
                throw new Exception("Crowd shortcut failed");
            Send(Key.R);
            StepGame(1 / 60f, controls.Poll(Vector2.Right));
        }
        for (int i = 0; i < 180 && Page == Screen.Fight; i++)
            StepGame(1 / 60f, new(Vector2.Zero, Vector2.Right));
        if (Page != Screen.PracticeDone || Fight.Kills != 12 || Prefs.Stage != 0 || Prefs.Wins != 0)
            throw new Exception("Toll drill did not finish or affected records");
        PageAge = 1; Send(Key.Enter);
        if (Fight.Formation != CrowdDrill.Toll || Fight.Kills != 0 || Fight.Doors.Count != 12)
            throw new Exception("Crowd drill retry");
        Send(Key.T);
        if (Fight.Formation != CrowdDrill.Waves || Fight.Waves != 4 || Fight.Doors.Count != 6)
            throw new Exception("Could not restore regular siege");
        Send(Key.Escape); Select(Choice.Leave); Select(Choice.Confirm);
        GD.Print("CROWD PASS T / 1 / 2 / 3 / twelve kills / replay / four waves / records unchanged");
    }
}

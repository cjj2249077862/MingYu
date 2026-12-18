using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Exercised only when the local launcher is started with --verify.
public partial class Main
{
    bool tourEnabled, checkedPractice, firstPause, lost, secondStart;
    int tourFrame, lastPage, cardsSeen;
    readonly List<double> timings = new();
    readonly HashSet<string> photos = new();
    ulong lastTick;
    Screen lastScreen;
    void TourShot(string name)
    {
        if (counterMovie || !photos.Add(name)) return;
        // Off-screen Windows displays can skip presenting a minimized frame.
        RenderingServer.ForceDraw(false);
        using var shot = GetViewport().GetTexture().GetImage();
        if (shot.SavePng(previewPath + "/real-" + name + ".png") != Error.Ok) throw new Exception("Cannot save " + name);
    }
    void Send(Key key)
    {
        using var input = new InputEventKey { Pressed = true, Keycode = key, PhysicalKeycode = key };
        HandleInput(input);
    }
    void VerifyPractice()
    {
        Send(Key.H);
        if (Page != Screen.Guide) throw new Exception("Guide");
        Send(Key.Escape);
        foreach (var (key, stage) in new[] { (Key.T, Rooms.Siege), (Key.B, Rooms.Finale) })
        {
            Send(key);
            if (!Fight.Training || Fight.Stage != stage || Fight.Player.Energy != 4)
                throw new Exception("Practice start");
            Send(Key.R);
            using (var stray = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left })
                _Input(stray);
            var cmd = controls.Poll(Vector2.Up);
            if (!controls.Replay || !cmd.R || cmd.Swing || cmd.Held || cmd.MoveDir != Vector2.Zero)
                throw new Exception("Desktop input contaminated the scripted practice");
            StepGame(1 / 60f, cmd);
            if (Fight.Player.Action != Move.Ultimate) throw new Exception("Practice R");
            for (int frame = 0; frame < 7200 && Page == Screen.Fight; frame++)
                StepGame(1 / 60f, Autoplay.Decide(Fight));
            if (Page != Screen.PracticeDone || Prefs.Stage != 0 || Prefs.Wins != 0)
                throw new Exception("Training result");
            Send(Key.Escape);
        }
        VerifyCrowdShortcuts();
        VerifyArtTrials();
        VerifyNightShortcuts();
        GD.Print("PRACTICE PASS guide / siege / duel / R / records unchanged");
    }
    void Tour()
    {
        try
        {
            tourFrame++;
            if (tourFrame > 4700) throw new Exception("QA timeout");
            if (Page != lastScreen) { lastScreen = Page; lastPage = tourFrame; GD.Print("UI ", Page, " room ", Fight.Stage, " HP ", Fight.Player.Life); }
            if (tourFrame - lastPage < 5) return;
            PageAge = 1;
            switch (Page)
            {
                case Screen.Title:
                    TourShot("title");
                    if (!checkedPractice)
                    {
                        VerifyPractice();
                        VerifySchoolRewards();
                        VerifyNightCampaign();
                        checkedPractice = true;
                        Send(Key.N);
                        return;
                    }
                    using (var mouse = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = new(321, 475) })
                        HandleInput(mouse);
                    if (Page != Screen.Schools || ChoosingTrial) throw new Exception("Start button");
                    break;
                case Screen.Night:
                    TourShot("night-menu");
                    if (Hud.Hit(new(1260, 490)) != Choice.Third || Hud.Hit(new(800, 710)) != Choice.NextSchool)
                        throw new Exception("Night practice mouse targets");
                    Send(Key.Escape);
                    checkingGuard = true;
                    Send(Key.B);
                    break;
                case Screen.Schools:
                    TourShot("schools");
                    Send(Key.Key1);
                    if (Page != Screen.Fight || Fight.Player.Arts[Art.Soul] != 1) throw new Exception("School selection");
                    break;
                case Screen.Fight:
                    if (checkingGuard) { CheckCounter(); return; }
                    if (!firstPause) { firstPause = true; Send(Key.Escape); break; }
                    if (secondStart)
                    {
                        if (Fight.Player.Gifts.Count > 0 || Fight.Player.Arts.Total != 1 || Fight.Kills > 0 ||
                            Fight.Player.Life != 900 || Fight.Player.Energy != 0 || cardsSeen != 5)
                            throw new Exception("Replay not clean");
                        GD.Print("TOUR PASS title-click / pause / death / replay / rewards x5 / 7 rooms / win / replay");
                        timings.Sort();
                        if (timings.Count > 0) GD.Print($"QA accelerated run x6, frames {timings.Count}, median {timings[timings.Count / 2]:F2} ms");
                        Shutdown(); tourEnabled = false; return;
                    }
                    if (!lost)
                    {
                        for (int i = 0; i < 20 && Page == Screen.Fight; i++) StepGame(1 / 60f, new());
                        return;
                    }
                    RoomIntro = 0;
                    if (Fight.Stage == Rooms.Siege && Fight.Foes.Count >= 8) TourShot("crowd");
                    if (Fight.Stage == Rooms.Finale && Fight.Boss?.Intent == Intent.Wind && Fight.Boss.Clock < .48f) TourShot("duel");
                    if (Fight.Stage == Rooms.Finale && Fight.Player.Counter > 1) TourShot("parry");
                    if (Fight.Stage == Rooms.Siege && Fight.Player.Action == Move.Ultimate && Fight.Player.Age > .55f && Fight.Stop == 0) TourShot("blast");
                    if (Fight.Stage == Rooms.Finale && Fight.Boss?.Attack == Strike.Quake && Fight.Boss.Intent == Intent.Wind && Fight.Boss.Clock < .65f) TourShot("quake");
                    ulong now = Godot.Time.GetTicksUsec();
                    if (lastTick > 0) timings.Add((now - lastTick) / 1000.0); lastTick = now;
                    for (int i = 0; i < 6 && Page == Screen.Fight; i++) StepGame(1 / 60f, Autoplay.Decide(Fight));
                    break;
                case Screen.Death:
                    if (lost) throw new Exception("Second attempt died");
                    TourShot("death"); lost = true; Send(Key.Enter); break;
                case Screen.Pause:
                    if (!checkingGuard) TourShot("pause");
                    Send(Key.Escape);
                    break;
                case Screen.Pick:
                    if (Fight.Player.Arts[Art.Soul] != cardsSeen + 1 || NextArt != Art.Soul)
                        throw new Exception("Lost a school rank before reward");
                    TourShot(Fight.Stage == Rooms.Fork ? "fifth-gift" : "pick"); cardsSeen++; Send(Key.Key1); break;
                case Screen.Path: TourShot(Fight.Stage == 4 ? "third-branch" : "branch"); Send(Key.Key1); break;
                case Screen.Summit:
                    if (Fight.Assault.Fallen != Fight.Assault.Total || Fight.Player.Gifts.Count != 5)
                        throw new Exception("Skipped reinforcements or rewards");
                    TourShot("summit"); Send(Key.Enter); break;
                case Screen.Win:
                    if (Fight.Player.Arts[Art.Soul] != 5) throw new Exception("Missing final rank");
                    TourShot("win"); secondStart = true; Send(Key.Enter); break;
                default: throw new Exception("unexpected page");
            }
        }
        catch (Exception e) { GD.PrintErr("TOUR FAIL ", e); tourEnabled = false; GetTree().Quit(1); }
    }
}

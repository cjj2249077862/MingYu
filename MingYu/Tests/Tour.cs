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
        _Input(input);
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
            StepGame(1 / 60f, controls.Poll(Vector2.Up));
            if (Fight.Player.Action != Move.Ultimate) throw new Exception("Practice R");
            for (int frame = 0; frame < 7200 && Page == Screen.Fight; frame++)
                StepGame(1 / 60f, Autoplay.Decide(Fight));
            if (Page != Screen.PracticeDone || Prefs.Stage != 0 || Prefs.Wins != 0)
                throw new Exception("Training result");
            Send(Key.Escape);
        }
        GD.Print("PRACTICE PASS guide / siege / duel / R / records unchanged");
    }
    void Tour()
    {
        try
        {
            tourFrame++;
            if (tourFrame > 2000) throw new Exception("QA timeout");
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
                        checkedPractice = true;
                        checkingGuard = true;
                        Send(Key.B);
                        return;
                    }
                    using (var mouse = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = new(321, 475) })
                        _Input(mouse);
                    if (Page != Screen.Fight) throw new Exception("Start button");
                    break;
                case Screen.Fight:
                    if (checkingGuard) { CheckCounter(); return; }
                    if (!firstPause) { firstPause = true; Send(Key.Escape); break; }
                    if (secondStart)
                    {
                        if (Fight.Player.Gifts.Count > 0 || Fight.Kills > 0 || Fight.Player.Life != 900 || Fight.Player.Energy != 0 || cardsSeen != 4)
                            throw new Exception("Replay not clean");
                        GD.Print("TOUR PASS title-click / pause / death / replay / rewards x4 / 5 rooms / win / replay");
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
                case Screen.Pick: TourShot("pick"); cardsSeen++; Send(Key.Key1); break;
                case Screen.Path: TourShot("branch"); Send(Key.Key1); break;
                case Screen.Win: TourShot("win"); secondStart = true; Send(Key.Enter); break;
                default: throw new Exception("unexpected page");
            }
        }
        catch (Exception e) { GD.PrintErr("TOUR FAIL ", e); tourEnabled = false; GetTree().Quit(1); }
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Exercised only when the local launcher is started with --verify.
public partial class Main
{
    bool tourEnabled, checkedPractice, firstPause, lost, secondStart;
    int tourFrame, lastPage, cardsSeen, tourExit;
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
            if (tourFrame > 6500) throw new Exception("QA timeout");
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
                        checkingGuard = true;
                        Send(Key.B);
                        // Let the title redraw with its clickable button list
                        // before the scripted pointer press. The duel runs
                        // first and returns to Title via the normal menus.
                        return;
                    }
                    using (var mouse = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left, Position = new(321, 475) })
                        HandleInput(mouse);
                    if (Page != Screen.Schools || ChoosingTrial) throw new Exception("Start button");
                    break;
                case Screen.Schools:
                    TourShot("schools");
                    Send(Key.Key1);
                    if (Page != Screen.Fight || Journey == null || Journey.BaseSchool != Art.Soul ||
                        Fight.Player.Arts[Art.Soul] != 1 || Fight.Player.Arts.Total != 1 || Fight.Player.Gifts.Count != 0)
                        throw new Exception("School selection");
                    break;
                case Screen.Fight:
                    if (checkingGuard) { CheckCounter(); return; }
                    if (!firstPause) { firstPause = true; Send(Key.Escape); break; }
                    if (secondStart)
                    {
                        if (Journey == null || Journey.Current.Depth != 1 || Journey.ClearedRooms != 0 ||
                            Fight.Player.Gifts.Count > 0 || Fight.Player.Arts.Total != 1 || Fight.Kills > 0 ||
                            Fight.Player.Life != 900 || Fight.Player.Energy != 0 || cardsSeen != 7)
                            throw new Exception("Replay not clean");
                        GD.Print("TOUR PASS title-click / pause / branching doors / single reward x7 / eight rooms / boss win / replay");
                        timings.Sort();
                        if (timings.Count > 0) GD.Print($"QA accelerated run x6, frames {timings.Count}, median {timings[timings.Count / 2]:F2} ms");
                        Shutdown(); tourEnabled = false; return;
                    }
                    RoomIntro = 0;
                    if (Fight.Cleared)
                    {
                        var run = Journey;
                        var gate = run.Current.Layout.Gate(run.Exits.Length, tourExit);
                        string exitShot = run.Exits.Length == 3 ? "exit-three" : "exit-choice";
                        if (previewPath != null && !photos.Contains(exitShot))
                        {
                            // Let the last impact numerals, flashes and falling
                            // bodies finish before the documentation shot. The
                            // short idle is skipped if the hero already stands
                            // in a gate's walk-in radius.
                            bool clearOfGates = true;
                            for (int i = 0; i < run.Exits.Length; i++)
                                clearOfGates &= Fight.Player.Pos.DistanceTo(run.Current.Layout.Gate(run.Exits.Length, i)) > 2.4f;
                            if (clearOfGates)
                                for (int i = 0; i < 48 && Page == Screen.Fight; i++)
                                {
                                    StepGame(1 / 60f, new(Vector2.Zero, Fight.Player.Pos + Vector2.Up));
                                    Hud.UpdateFx(1 / 60f, Fight.WorldRate);
                                }
                            if (Page == Screen.Fight) View.Draw(Fight, Timer, 0, false, Prefs.Shake);
                        }
                        TourShot(exitShot);
                        if (previewPath != null && Fight.Player.Pos.DistanceTo(gate) < 4.8f && !photos.Contains("exit-near"))
                            TourShot("exit-near");
                        int depth = run.Current.Depth;
                        for (int i = 0; i < 12 && Page == Screen.Fight && Journey.Current.Depth == depth; i++)
                        {
                            Vector2 from = Fight.Player.Pos;
                            Vector2 dir = Fight.Guide(from, gate, Battle.Dir(gate - from, Vector2.Up));
                            StepGame(1 / 60f, new(dir, gate));
                        }
                        break;
                    }
                    if (Fight.RoomClear.Active)
                    {
                        float clearTime = Fight.RoomClear.Elapsed;
                        if (clearTime > .12f) TourShot("clear-beat");
                        if (clearTime >= RoomClearBeat.FanAt && clearTime < RoomClearBeat.DepartAt)
                            TourShot("clear-hover");
                        if (clearTime > RoomClearBeat.DepartAt + .08f && clearTime < RoomClearBeat.Arrival - .015f)
                            TourShot("clear-flight");
                        if (clearTime >= RoomClearBeat.Arrival) TourShot("clear-land");
                    }
                    int visibleCrowd = 0;
                    foreach (var foe in Fight.Foes)
                    {
                        if (!foe.Alive) continue;
                        Vector2 at = View.Project(foe.Pos, .9f);
                        if (at.X > 250 && at.X < 1350 && at.Y > 170 && at.Y < 745) visibleCrowd++;
                    }
                    if (visibleCrowd >= 4 && Fight.Foes.Any(e => AttackWarnings.Active(e) && e.Attack == Strike.Thrust))
                        TourShot("horde-thrust");
                    if (visibleCrowd >= 4 && Fight.Foes.Any(e => AttackWarnings.Active(e) && e.Attack == Strike.Slash))
                        TourShot("horde-slash");
                    if (Fight.Foes.Any(e => AttackWarnings.Active(e) && e.Attack == Strike.Hex))
                        TourShot("hex");
                    if (visibleCrowd >= 8) TourShot(Fight.JourneyRoom.Kind == ExpeditionRoomKind.Elite ? "horde-elite" : "horde-normal");
                    if (Fight.JourneyRoom.Kind == ExpeditionRoomKind.Boss && Fight.Boss is Mob king)
                    {
                        if (king.Intent == Intent.Wind && king.Clock < .48f) TourShot("duel");
                        if (king.Intent == Intent.Wind && king.Attack == Strike.Rush && king.Clock is > .04f and < .27f) TourShot("boss-rush");
                        if (king.Intent == Intent.Wind && king.Attack == Strike.Verdict && king.Clock < .36f) TourShot("boss-verdict");
                        if (king.Attack == Strike.Rain && king.Mind != null && Fight.RainSwords.Count >= 2) TourShot("boss-rain");
                        if (king.Attack == Strike.Rain && king.Mind != null && Fight.RainSwords.Any(s => s.Landed && s.Age < .12f)) TourShot("boss-rain-impact");
                    }
                    if (Fight.JourneyRoom.Kind == ExpeditionRoomKind.Boss && Fight.Player.Counter > 1) TourShot("parry");
                    ulong now = Godot.Time.GetTicksUsec();
                    if (lastTick > 0) timings.Add((now - lastTick) / 1000.0); lastTick = now;
                    for (int i = 0; i < 8 && Page == Screen.Fight && !Fight.Cleared; i++) StepGame(1 / 60f, Autoplay.Decide(Fight));
                    break;
                case Screen.Pause:
                    if (!checkingGuard) TourShot("pause");
                    Send(Key.Escape);
                    break;
                case Screen.Reward:
                {
                    var run = Journey;
                    if (run == null || !run.RewardPending || !Fight.Cleared || run.Current.Depth != cardsSeen + 1 ||
                        run.Offers.Length != 3 || !Fight.Player.Arts.Active)
                        throw new Exception("Expedition reward state");
                    TourShot(run.Current.Kind == ExpeditionRoomKind.Elite ? "reward-elite" : "reward-normal");
                    int pick = Array.FindIndex(run.Offers, o => o.Kind == ExpeditionRewardKind.School && o.Art == Art.Soul);
                    if (pick < 0)
                        pick = JourneyTestReward([(int)ExpeditionRewardKind.Gift, (int)ExpeditionRewardKind.Heal, (int)ExpeditionRewardKind.School], run.Offers);
                    int life = Fight.Player.Life, gifts = Fight.Player.Gifts.Count, ranks = Fight.Player.Arts.Total;
                    var chosen = run.Offers[pick];
                    Send(DigitKey(pick));
                    if (Page != Screen.Fight || run.RewardPending || !Fight.Cleared) throw new Exception("Reward did not return to exit walk");
                    if (chosen.Kind == ExpeditionRewardKind.Heal && Fight.Player.Life != Math.Min(900, life + chosen.Amount)) throw new Exception("Tour heal mismatch");
                    if (chosen.Kind == ExpeditionRewardKind.Gift && (Fight.Player.Gifts.Count != gifts + 1 || Fight.Player.Arts.Total != ranks)) throw new Exception("Tour seal mismatch");
                    if (chosen.Kind == ExpeditionRewardKind.School && (Fight.Player.Arts.Total != ranks + 1 || Fight.Player.Gifts.Count != gifts)) throw new Exception("Tour school mismatch");
                    cardsSeen++;
                    tourExit = JourneyTestExit(Art.Soul);
                    break;
                }
                case Screen.Win:
                    if (Journey == null || !Journey.Finished || Journey.ClearedRooms != ExpeditionRun.Floors ||
                        Journey.Visited.Count != ExpeditionRun.Floors || Fight.Player.Arts[Art.Soul] != 5 ||
                        Prefs.Wins != 2)
                        throw new Exception("Expedition win state");
                    TourShot("win"); secondStart = true; Send(Key.Enter); break;
                default: throw new Exception("unexpected page");
            }
        }
        catch (Exception e) { GD.PrintErr("TOUR FAIL ", e); tourEnabled = false; GetTree().Quit(1); }
    }
}

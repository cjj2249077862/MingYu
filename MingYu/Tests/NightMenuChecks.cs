using Godot;
using System;
using System.Linq;

public partial class Main
{
    void VerifyNightShortcuts()
    {
        var before = (Prefs.Stage, Prefs.Combo, Prefs.Wins);
        Send(Key.N);
        if (Page != Screen.Night) throw new Exception("Night menu");
        Send(Key.Left); Send(Key.Right);
        Send(Key.Key1);
        if (Fight.Lamps == null || !Fight.NightPractice || Fight.Player.Arts[Art.Mountain] != 5 ||
            Fight.Player.Gifts.Count > 0 || Fight.Player.Energy != 4) throw new Exception("Market practice");
        Send(Key.Tab);
        if (Fight.Player.Arts.Active || Fight.Lamps == null) throw new Exception("Night original");
        Send(Key.Tab);
        if (Fight.Player.Arts[Art.Soul] != 5) throw new Exception("Night soul");
        FinishPracticeRoom();
        if (Page != Screen.PracticeDone || Fight.Lamps.Broken != 3) throw new Exception("Market did not finish");
        PageAge = 1;
        Send(Key.Enter);
        if (Page != Screen.Fight || Fight.Lamps?.Broken != 0 || Fight.Kills != 0) throw new Exception("Market replay");
        Send(Key.Key2);
        for (int i = 0; i < 160 && Fight.Play?.Cue != StageCue.Exchange; i++) StepGame(1 / 60f, new());
        if (Fight.Play?.Cue != StageCue.Exchange)
        {
            GD.PrintErr($"NIGHT theater debug cue={Fight.Play?.Cue} rec={Fight.Play?.Recovery} master={Fight.Play?.Master?.Pos}/{Fight.Play?.Master?.Intent} actor0={Fight.Play?.Actors[0]?.Pos}/{Fight.Play?.Actors[0]?.Intent} actor1={Fight.Play?.Actors[1]?.Pos}/{Fight.Play?.Actors[1]?.Intent} center={Fight.Camera.Center} player={Fight.Player.Pos} doors={Fight.Doors.Count} spawn={Fight.SpawnIn}");
            throw new Exception("Exchange did not start");
        }
        float timer = Fight.Play.Remaining;
        Send(Key.Escape);
        if (Page != Screen.Pause || Fight.Play.Remaining != timer) throw new Exception("Practice pause");
        Send(Key.Key1); Send(Key.G);
        Send(Key.Escape);
        if (Page != Screen.Fight || Fight.Play?.Remaining != timer || controls.Poll(Vector2.Zero).Drum)
            throw new Exception("Wrong shortcut escaped pause");
        FinishPracticeRoom();
        if (Page != Screen.PracticeDone || Fight.Play.Master.Alive) throw new Exception("Theater did not finish");
        Send(Key.Key3); Send(Key.Tab);
        if (Fight.Assault == null || Fight.Player.Arts[Art.Orbit] != 5 || Fight.Play != null) throw new Exception("Stairs shortcut");
        for (int i = 0; i < 240 && !Fight.DrumReady; i++) StepGame(1 / 60f, new());
        Send(Key.G);
        var cmd = controls.Poll(Vector2.Up);
        if (!cmd.Drum || controls.Poll(Vector2.Up).Drum) throw new Exception("One-shot G not captured");
        StepGame(1 / 60f, cmd);
        if (Fight.Assault.Beats != 1) throw new Exception("G not accepted");
        FinishPracticeRoom();
        if (Page != Screen.PracticeDone || Fight.Kills != 96 || Fight.Assault.Fallen != 96)
            throw new Exception("Stairs did not finish");
        Select(Choice.Again);
        if (Fight.Kills != 0 || Fight.Assault.Beats > 0 || Fight.Assault.Fallen > 0 || Fight.Player.Life != 900 ||
            Fight.Player.Arts.Total != 5 || Fight.Player.Energy != 4)
            throw new Exception("Stairs replay");
        Send(Key.N); Send(Key.Right); Send(Key.Escape);
        if (Page != Screen.Title || before != (Prefs.Stage, Prefs.Combo, Prefs.Wins))
            throw new Exception("Night practice changed records");
        GD.Print("NIGHT PASS N / all shortcuts / three towers / puppet swap / pause / G / 96 kills / replay / no records");
    }

    void VerifyNightCampaign()
    {
        // A second start through the live menus now runs the whole branching
        // expedition with the Orbit school, including every walk-in exit and
        // the final boss. Legacy seven-room combat remains covered by logic.
        PlayLiveJourneyToWin(Art.Orbit);
        Title();
        GD.Print("NIGHT CAMPAIGN PASS second live expedition / eight rooms / walk-in choices / one reward each / boss / win");
    }
}

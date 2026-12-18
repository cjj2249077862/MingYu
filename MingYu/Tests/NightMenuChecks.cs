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
        if (Fight.Play?.Cue != StageCue.Exchange) throw new Exception("Exchange did not start");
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
        // Run the other fork through the live menus, including the fifth
        // gift, reroll and summit. Never edit enemy or player state.
        Send(Key.Enter); Send(Key.Key2);
        for (int room = 1; room <= Rooms.Fork; room++)
        {
            if (Fight.Stage != room || Fight.Training || Fight.Player.Arts.Total != Math.Min(5, room))
                throw new Exception("Wrong station or rank at " + room);
            FinishPracticeRoom();
            if (Page != Screen.Pick || Fight.Player.Gifts.Count != room - 1)
                throw new Exception("Missing gift at " + room);
            if (room == Rooms.Fork)
            {
                if (!Reroll || !Fight.Hard || Fight.Play.Master.Alive) throw new Exception("Theater reward");
                var original = Cards.ToArray();
                Send(Key.Right);
                Send(Key.Tab);
                if (NextArt != Art.Orbit || Reroll || Cards.SequenceEqual(original))
                    throw new Exception("Theater reroll");
                var after = Cards.ToArray();
                Send(Key.Tab);
                if (!Cards.SequenceEqual(after)) throw new Exception("Double reroll");
            }
            PageAge = 1; Send(Key.Key2);
            if (Rooms.HasChoice(room + 1))
            {
                if (Page != Screen.Path) throw new Exception("Missing fork");
                PageAge = 1;
                Send(room == 4 ? Key.Key2 : Key.Key1);
            }
        }
        if (Fight.Stage != Rooms.Stairs || Fight.Player.Gifts.Count != 5 || Fight.Player.Arts[Art.Orbit] != 5)
            throw new Exception("Rank overflow or lost fifth gift");
        FinishPracticeRoom();
        if (Page != Screen.Summit || Fight.Assault.Fallen != StairAssault.Headcount)
            throw new Exception("No rest at the summit");
        Send(Key.Enter);
        if (Page != Screen.Summit) throw new Exception("Summit did not absorb old input");
        Send(Key.Escape); Send(Key.Escape);
        if (Page != Screen.Summit) throw new Exception("Cancel abandon at summit");
        var hero = Fight.Player;
        int life = hero.Life, energy = hero.Energy;
        PageAge = 1; Send(Key.Enter);
        if (Page != Screen.Fight || Fight.Stage != Rooms.Finale || hero.Life != life ||
            hero.Energy != energy || Fight.Player != hero || hero.Gifts.Count != 5 || Fight.Assault != null)
            throw new Exception("Temple transition lost run progress");
        Title();
        GD.Print("NIGHT CAMPAIGN PASS third fork / weaver / fifth gift / one reroll / rank cap / summit / temple");
    }
}
